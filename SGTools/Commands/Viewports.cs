using Autodesk.Revit.DB;
using System;

namespace SGTools.Commands
{
    // Helpers for views placed on a sheet, shared by the SG Tools buttons:
    // reading and safely setting Detail Numbers, and converting a point on
    // the sheet to the same point inside a view.
    public static class Viewports
    {
        // Revit refuses two views with the same number on one sheet, even for
        // a moment, so a view is parked on a temporary number while others move.
        // Each temporary number starts with this, followed by something unique.
        public const string TempPrefix = "SG_TEMP_";

        // A view's Detail Number, or "" if it has none (a legend).
        public static string GetNumber(Viewport viewport)
        {
            return viewport
                .get_Parameter(BuiltInParameter.VIEWPORT_DETAIL_NUMBER)
                .AsString() ?? "";
        }

        // Set a view's Detail Number. If Revit refuses, throw an error, so
        // the transaction undoes everything done so far.
        public static void SetNumber(Viewport viewport, string number)
        {
            Parameter param = viewport.get_Parameter(BuiltInParameter.VIEWPORT_DETAIL_NUMBER);
            if (!param.Set(number))
            {
                throw new InvalidOperationException($"Revit refused the number '{number}'.");
            }
        }

        // The conversion from a point on the sheet to the same point inside
        // the view (in model coordinates).
        public static Transform GetSheetToModel(Viewport viewport, View view)
        {
            Transform modelToPaper;
            Transform paperToSheet;

            if (view.ViewType != ViewType.DraftingView)
            {
                // Revit gives it in two steps: model to paper inside the view
                // (this step holds the scale), and paper inside the view to
                // sheet (where the view sits on the sheet). Joined and turned
                // round, they convert sheet to model.
                modelToPaper = view.GetModelToProjectionTransforms()[0]
                    .GetModelToProjectionTransform();
                paperToSheet = viewport.GetProjectionToSheetTransform();
                return paperToSheet.Multiply(modelToPaper).Inverse;
            }

            // A drafting view has no model, so Revit gives no conversion. Build
            // the same two steps by hand. Model to paper is just the scale.
            modelToPaper = Transform.Identity.ScaleBasis(1.0 / view.Scale);

            // Paper to sheet: the middle of the view's box on the sheet shows
            // the middle of its drawing (view.Outline, measured on paper).
            BoundingBoxUV outline = view.Outline;
            XYZ drawingMiddle = new XYZ((outline.Min.U + outline.Max.U) / 2,
                                        (outline.Min.V + outline.Max.V) / 2, 0);
            double turn = 0.0;
            if (viewport.Rotation == ViewportRotation.Clockwise)
            {
                turn = -Math.PI / 2;
            }
            else if (viewport.Rotation == ViewportRotation.Counterclockwise)
            {
                turn = Math.PI / 2;
            }
            // Read these three from the bottom up: move the drawing's middle
            // to the origin, turn it like the viewport, then move it to the
            // middle of the box.
            paperToSheet = Transform.CreateTranslation(viewport.GetBoxCenter())
                .Multiply(Transform.CreateRotation(XYZ.BasisZ, turn))
                .Multiply(Transform.CreateTranslation(drawingMiddle.Negate()));
            return paperToSheet.Multiply(modelToPaper).Inverse;
        }
    }
}