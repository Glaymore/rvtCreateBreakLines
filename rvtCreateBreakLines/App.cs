using Autodesk.Revit.UI;
using System;
using System.Linq;
using System.Reflection;
using System.Windows.Media.Imaging;

namespace rvtCreateBreakLines
{
    internal class rvtCreateBreakLinesApp : IExternalApplication
    {
        private const string TabName = "Dogma_КР";
        private const string PanelName = "Виды";

        public Result OnStartup(UIControlledApplication application)
        {
            try
            {
                string assemblyName = Assembly.GetExecutingAssembly().Location;
                try
                {
                    application.CreateRibbonTab(TabName);
                }
                catch { }

                RibbonPanel ribbonPanel = application.GetRibbonPanels(TabName).FirstOrDefault(p => p.Name == PanelName);

                if (ribbonPanel == null)
                {
                    ribbonPanel = application.CreateRibbonPanel(TabName, PanelName);
                }

                PushButtonData buttonData = new PushButtonData(name: "rvtCreateBreakLines", text: $"Линии{Environment.NewLine}обрыва", assemblyName: assemblyName, className: "rvtCreateBreakLines.Command");

                PushButton pushButton = ribbonPanel.AddItem(buttonData) as PushButton;

                pushButton.Image = new BitmapImage(new Uri(@"pack://application:,,,/rvtCreateBreakLines;component/Icons/rvtCreateBreakLines_16.ico"));
                pushButton.LargeImage = new BitmapImage(new Uri(@"pack://application:,,,/rvtCreateBreakLines;component/Icons/rvtCreateBreakLines_32.ico"));
                pushButton.ToolTip = "Создает линии обрыва на пересечении границы обрезки и конструкций";

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Error: rvtCreateBreakLines", ex.StackTrace);
                return Result.Failed;
            }
        }
        public Result OnShutdown(UIControlledApplication application)
        {
            try
            {
                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                TaskDialog.Show("Error: rvtCreateBreakLines", ex.StackTrace);
                return Result.Failed;
            }
        }
    }
}
