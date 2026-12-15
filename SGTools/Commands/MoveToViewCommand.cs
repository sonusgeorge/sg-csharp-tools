using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using SGTools.Dialogs;

namespace SGTools.Commands
{
    // Move text notes and detail lines drawn on a sheet into the view
    // underneath, keeping their place and printed size on paper.
    [Transaction(TransactionMode.Manual)]
    public class MoveToViewCommand : IExternalCommand
    {
        private const string ToolName = "Move to View";

        // The kinds of view this tool can move annotations into.
        private static readonly ViewType[] TargetViewTypes =
        {
            ViewType.FloorPlan,
            ViewType.CeilingPlan,
            ViewType.EngineeringPlan,
            ViewType.AreaPlan,
            ViewType.Section,
            ViewType.Elevation,
            ViewType.Detail,
            ViewType.DraftingView,
        };

        public Result Execute(ExternalCommandData commandData,
                              ref string message, ElementSet elements)
        {
            UIDocument uidoc = commandData.Application.ActiveUIDocument;
            Document doc = uidoc.Document;

            // 1. Check that the open view is a sheet. If it isn't, say so and stop.
            ViewSheet sheet = doc.ActiveView as ViewSheet;
            if (sheet == null)
            {
                TaskDialog.Show(ToolName,
                    "Open a sheet first, then run this tool.\n\n" +
                    "If you are working inside a view on a sheet, deactivate it first " +
                    "(right-click, Deactivate View).");
                return Result.Cancelled;
            }

            // 2. Get the annotations. Use the ones already selected, if any are
            //    text notes or detail lines on this sheet. Otherwise ask the user
            //    to pick them, then click Finish. Nothing picked, or Esc: stop quietly.
            List<Element> annotations = new List<Element>();
            foreach (ElementId elementId in uidoc.Selection.GetElementIds())
            {
                Element element = doc.GetElement(elementId);
                if (AnnotationFilter.IsMovable(element, sheet))
                {
                    annotations.Add(element);
                }
            }

            if (annotations.Count == 0)
            {
                PickBanner banner = new PickBanner(
                    "Select the annotations to move, then click Finish",
                    commandData.Application, "Esc to cancel");
                banner.Show();
                try
                {
                    IList<Reference> references = uidoc.Selection.PickObjects(
                        ObjectType.Element,
                        new AnnotationFilter(sheet),
                        "Select text notes and detail lines. Click Finish when done.");
                    foreach (Reference reference in references)
                    {
                        annotations.Add(doc.GetElement(reference));
                    }
                }
                catch (Autodesk.Revit.Exceptions.OperationCanceledException)
                {
                    return Result.Cancelled;
                }
                finally
                {
                    banner.Close();
                }

                if (annotations.Count == 0)
                {
                    return Result.Cancelled;
                }
            }

            // 3. Ask the user to click the view to move them into. Esc: stop.
            Viewport viewport;
            PickBanner viewBanner = new PickBanner("Click the view to move them into",
                                                   commandData.Application, "Esc to cancel");
            viewBanner.Show();
            try
            {
                Reference reference = uidoc.Selection.PickObject(
                    ObjectType.Element,
                    new ViewportFilter(),
                    "Click the target view. Esc to cancel.");
                viewport = (Viewport)doc.GetElement(reference);
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                return Result.Cancelled;
            }
            finally
            {
                viewBanner.Close();
            }
            View view = (View)doc.GetElement(viewport.ViewId);

            // 4. Check the view can take the annotations: it must be a plan,
            //    section, elevation, detail or drafting view, and its crop region
            //    must not be split into parts (each part has its own conversion).
            if (!TargetViewTypes.Contains(view.ViewType))
            {
                TaskDialog.Show(ToolName,
                    $"This tool can't move annotations into a {view.ViewType} view.\n\n" +
                    "Pick a plan, section, elevation, detail or drafting view.");
                return Result.Cancelled;
            }

            if (view.ViewType != ViewType.DraftingView
                && view.GetModelToProjectionTransforms().Count != 1)
            {
                TaskDialog.Show(ToolName,
                    $"The crop region of {view.Name} is split into parts.\n\n" +
                    "This tool can't move annotations into a view with a split " +
                    "crop region yet.");
                return Result.Cancelled;
            }

            // 5. Work out the sheet to model conversion for this view.
            Transform sheetToModel = Viewports.GetSheetToModel(viewport, view);

            // 6. If any annotation lies outside the view's box on the sheet, the
            //    wrong view may have been clicked, and inside the view the crop
            //    region may hide it. Ask before going on.
            int outside = annotations.Count(a => !IsInside(a, sheet, viewport));
            if (outside > 0)
            {
                TaskDialogResult answer = TaskDialog.Show(ToolName,
                    $"{outside} of the {annotations.Count} annotations lie outside " +
                    $"{view.Name} on the sheet.\n\n" +
                    "Check that you clicked the right view. Inside the view, the crop " +
                    "region may hide them.\n\nMove them anyway?",
                    TaskDialogCommonButtons.Yes | TaskDialogCommonButtons.No);
                if (answer != TaskDialogResult.Yes)
                {
                    return Result.Cancelled;
                }
            }

            // 7. Move everything as one undo step: copy or redraw each annotation
            //    inside the view, then delete the original from the sheet. If Revit
            //    refuses any part, the transaction undoes all of it and we say so.
            using (Transaction transaction = new Transaction(doc, ToolName))
            {
                transaction.Start();
                try
                {
                    foreach (Element annotation in annotations)
                    {
                        if (annotation is TextNote note)
                        {
                            MoveNote(doc, note, sheet, view, sheetToModel);
                        }
                        else
                        {
                            MoveLine(doc, (DetailCurve)annotation, view, sheetToModel);
                        }
                        doc.Delete(annotation.Id);
                    }
                    if (transaction.Commit() != TransactionStatus.Committed)
                    {
                        throw new InvalidOperationException("Revit did not save the change.");
                    }
                }
                catch (Exception error)
                {
                    if (transaction.HasStarted() && !transaction.HasEnded())
                    {
                        transaction.RollBack();
                    }
                    TaskDialog.Show(ToolName,
                        "Revit refused the change, so nothing was moved.\n\n" + error.Message);
                    return Result.Cancelled;
                }
            }

            // 8. Runs only if nothing went wrong: say what moved where, in a
            //    teal banner that closes by itself after 3 seconds.
            string movedText = annotations.Count == 1
                ? "1 annotation"
                : $"{annotations.Count} annotations";
            PickBanner done = new PickBanner($"Moved {movedText} into {view.Name}.",
                                             commandData.Application, "");
            done.ShowFor(3);
            return Result.Succeeded;
        }

        // True if the element lies wholly inside the view's box on the sheet.
        private static bool IsInside(Element element, ViewSheet sheet, Viewport viewport)
        {
            BoundingBoxXYZ elementBox = element.get_BoundingBox(sheet);
            Outline viewBox = viewport.GetBoxOutline();
            return viewBox.MinimumPoint.X <= elementBox.Min.X
                && elementBox.Max.X <= viewBox.MaximumPoint.X
                && viewBox.MinimumPoint.Y <= elementBox.Min.Y
                && elementBox.Max.Y <= viewBox.MaximumPoint.Y;
        }

        // The point moved straight onto the view's plane (the flat surface the
        // view draws on), which passes through planePoint and faces along normal.
        private static XYZ OntoPlane(XYZ point, XYZ planePoint, XYZ normal)
        {
            double distance = (point - planePoint).DotProduct(normal);
            return point - normal * distance;
        }

        // Copy a text note from the sheet into the view, then put it and its
        // leaders where they were on the paper.
        private static void MoveNote(Document doc, TextNote note, ViewSheet sheet,
                                     View view, Transform sheetToModel)
        {
            ElementId copyId = ElementTransformUtils.CopyElements(
                sheet, new List<ElementId> { note.Id }, view, null, null).First();
            TextNote copy = (TextNote)doc.GetElement(copyId);

            // Revit puts the copy on the view's plane, but at the note's sheet
            // numbers. Remember that plane, then move the copy to its converted
            // point, kept on the plane.
            XYZ planePoint = copy.Coord;
            XYZ normal = view.ViewDirection;
            XYZ target = OntoPlane(sheetToModel.OfPoint(note.Coord), planePoint, normal);
            ElementTransformUtils.MoveElement(doc, copyId, target - copy.Coord);

            // In a viewport turned on the sheet, the copy comes in turned too.
            // Turn it about its own point so it reads the same way on the paper
            // as before.
            XYZ wanted = sheetToModel.OfVector(note.BaseDirection);
            double turn = copy.BaseDirection.AngleOnPlaneTo(wanted, normal);
            Line axis = Line.CreateUnbound(copy.Coord, normal);
            ElementTransformUtils.RotateElement(doc, copyId, axis, turn);

            // The leaders kept their paper lengths, so at 1:100 they are 100
            // times too short. Put each end and elbow on its converted point.
            IList<Leader> oldLeaders = note.GetLeaders();
            IList<Leader> newLeaders = copy.GetLeaders();
            for (int i = 0; i < oldLeaders.Count; i++)
            {
                newLeaders[i].End = OntoPlane(
                    sheetToModel.OfPoint(oldLeaders[i].End), planePoint, normal);
                newLeaders[i].Elbow = OntoPlane(
                    sheetToModel.OfPoint(oldLeaders[i].Elbow), planePoint, normal);
            }
        }

        // Draw the detail line again inside the view, at its converted size and
        // place, with the same line style.
        private static void MoveLine(Document doc, DetailCurve line, View view,
                                     Transform sheetToModel)
        {
            Curve curve = line.GeometryCurve.CreateTransformed(sheetToModel);
            DetailCurve newLine = doc.Create.NewDetailCurve(view, curve);
            newLine.LineStyle = line.LineStyle;
        }
    }
}
