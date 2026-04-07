using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using rvtCreateBreakLines.Models;
using rvtCreateBreakLines.Views;
using System;

namespace rvtCreateBreakLines
{
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]

    public class Command : IExternalCommand
    {
        internal static UIApplication uiapp;
        internal static UIDocument uidoc;
        internal static Document doc;

        const string commandName = "Линии обрыва";

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            uiapp = commandData.Application;
            uidoc = uiapp.ActiveUIDocument;
            doc = uidoc.Document;

            try
            {
                RevitModel revitModel = new RevitModel(uiapp, commandName);

                if (revitModel.CheckActiveView())
                {
                    FamilySymbol breakeLineFamilySymbol = revitModel.GetBreakeLineFamily();

                    if (breakeLineFamilySymbol != null)
                    {
                        using (Transaction transaction = new Transaction(doc))
                        {
                            transaction.Start("CreateBreakLines");

                            revitModel.CreateBreakLines(breakeLineFamilySymbol);

                            transaction.Commit();
                        }
                    }
                }

                return Result.Succeeded;
            }
            catch (Exception ex)
            {
                new MessageWindow(commandName, ex.Message + "\n\n" + ex.StackTrace).ShowDialog();
                return Result.Cancelled;
            }
        }
    }
}
