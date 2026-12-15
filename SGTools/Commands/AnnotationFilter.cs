using Autodesk.Revit.DB;
using Autodesk.Revit.UI.Selection;

namespace SGTools.Commands
{
    // Tells Revit which elements the user is allowed to click:
    // only text notes and detail lines drawn on this sheet itself.
    public class AnnotationFilter : ISelectionFilter
    {
        private readonly ViewSheet sheet;

        public AnnotationFilter(ViewSheet sheet)
        {
            this.sheet = sheet;
        }

        public bool AllowElement(Element element)
        {
            return IsMovable(element, sheet);
        }

        public bool AllowReference(Reference reference, XYZ position)
        {
            return false;
        }

        // True for a text note or detail line that was drawn on this sheet
        // itself, not inside one of its views. Also used by the command to
        // check what was already selected.
        public static bool IsMovable(Element element, ViewSheet sheet)
        {
            if (!(element is TextNote) && !(element is DetailCurve))
            {
                return false;
            }
            return element.OwnerViewId == sheet.Id;
        }
    }
}
