using System;
using System.Collections.Generic;
using System.Reflection;
using Autodesk.Revit.UI;
using SGTools.Commands;
using Autodesk.Revit.UI.Events;

namespace SGTools
{
    // Runs once when Revit starts, and builds the SG Tools 2.0 tab.
    public class App : IExternalApplication
    {
        // Every button and the name of its picture, kept so the pictures
        // can be swapped when Revit's theme changes.
        private Dictionary<PushButton, string> buttonIcons = new Dictionary<PushButton, string>();      
        public Result OnStartup(UIControlledApplication application)
        {
            // 1. Make the tab and a Sheets panel on it.
            application.CreateRibbonTab("SG Tools 2.0");
            RibbonPanel panel = application.CreateRibbonPanel("SG Tools 2.0", "Sheets");

            // 2. Add a button for each tool.
            AddButton(panel, "ViewNumberTitle", "View Number\n+ Title",
                typeof(ViewNumberTitleCommand), "view-number-title",
                "Renumber and retitle the views on a sheet.",
                "Changes a view's Detail Number and its Title on Sheet. If the number " +
                "already belongs to another view on the sheet, the two views swap numbers.\n\n" +
                "1. Open a sheet and click this button.\n" +
                "2. Click a view on the sheet.\n" +
                "3. Type the new number, the new title, or both. Press Enter.\n" +
                "4. Click the next view, or press Esc to finish.\n\n" +
                "Each change is one undo step. A legend has no number, so only its " +
                "title can be changed.\n\n" +
                "Version 1.1 (October 2026). Tested in Revit 2024 and 2027. Press F1 for the full guide.",
                "https://github.com/sonusgeorge/sg-csharp-tools#view-number--title");

            AddButton(panel, "AutoNumberViews", "Auto Number\nViews",
                typeof(AutoNumberViewsCommand), "auto-number-views",
                "Number the views on a sheet by where they sit.",
                "Gives the views on the open sheet the Detail Numbers 1, 2, 3... in " +
                "reading order. Columns first: each column top to bottom, columns left " +
                "to right. Rows first: each row left to right, rows top to bottom.\n\n" +
                "1. Open a sheet and click this button.\n" +
                "2. Click Columns first or Rows first.\n" +
                "3. Check the new numbers on the sheet.\n\n" +
                "Your last choice is highlighted next time, and Enter picks it. Legends " +
                "and schedules are skipped. Numbering always starts at 1. All the changes " +
                "are one undo step. If the views are already in order, nothing is changed.\n\n" +
                "Version 1.0 (November 2026). Tested in Revit 2024 and 2027. Press F1 for the full guide.",
                "https://github.com/sonusgeorge/sg-csharp-tools#auto-number-views");

            AddButton(panel, "MoveToView", "Move to\nView",
                typeof(MoveToViewCommand), "move-to-view",
                "Move annotations drawn on a sheet into the view underneath.",
                "Text notes and detail lines drawn on the sheet by mistake stay behind " +
                "when the view is moved. This tool moves them into the view, in the same " +
                "place on the paper and at the same printed size, so from then on they " +
                "move with the view.\n\n" +
                "1. Open the sheet and select the annotations. Or click this button " +
                "first, select them, then click Finish.\n" +
                "2. Click the view to move them into.\n" +
                "3. A teal banner says how many were moved.\n\n" +
                "Only text notes and detail lines drawn on the sheet itself can be picked. " +
                "Works with plan, section, elevation, detail and drafting views, but not " +
                "with a view whose crop region is split. If an annotation lies outside the " +
                "view, you are asked first: the view's crop region may hide it. Text notes " +
                "keep their type and leaders, lines keep their style. Everything is one " +
                "undo step.\n\n" +
                "Version 1.0 (December 2026). Tested in Revit 2027. Press F1 for the full guide.",
                "https://github.com/sonusgeorge/sg-csharp-tools#move-to-view");

            // Revit's light/dark theme can change while it runs.
            // When it does, run OnThemeChanged.
            application.ThemeChanged += OnThemeChanged;

            return Result.Succeeded;
        }

        public Result OnShutdown(UIControlledApplication application)
        {
            application.ThemeChanged -= OnThemeChanged;            
            return Result.Succeeded;
        }
        // Make one button on the panel that runs the given command from this dll.
        private void AddButton(RibbonPanel panel, string name, string text,
                               Type command, string icon,
                               string toolTip, string longDescription, string helpUrl)
        {
            string dllPath = Assembly.GetExecutingAssembly().Location;
            PushButtonData buttonData = new PushButtonData(name, text, dllPath, command.FullName);
            // The short line shown on hover, and the longer text shown
            // when you keep hovering.
            buttonData.ToolTip = toolTip;
            buttonData.LongDescription = longDescription;
            // F1 while hovering opens the tool's section of the README.
            buttonData.SetContextualHelp(new ContextualHelp(ContextualHelpType.Url, helpUrl));
            buttonData.LargeImage = Icons.Load(icon);

            PushButton button = (PushButton)panel.AddItem(buttonData);
            buttonIcons[button] = icon;
        }        
        // Load every button's picture again, which picks the one for the new theme.
        private void OnThemeChanged(object sender, ThemeChangedEventArgs e)
        {
            foreach (KeyValuePair<PushButton, string> pair in buttonIcons)
            {
                pair.Key.LargeImage = Icons.Load(pair.Value);
            }
        }
    }
}