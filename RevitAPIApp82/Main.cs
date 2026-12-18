using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.IO;

namespace RevitAPIApp82
{
    /// <summary>
    /// Экспорт активного документа в формат Navisworks (*.nwc).
    /// Если активный вид — 3D-вид, экспортируется только он, иначе — вся модель.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    public class Main : IExternalCommand
    {
        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            try
            {
                UIApplication uiapp = commandData.Application;
                UIDocument uidoc = uiapp.ActiveUIDocument;
                if (uidoc == null)
                {
                    message = "Нет открытого документа.";
                    return Result.Failed;
                }
                Document doc = uidoc.Document;

                if (doc.IsFamilyDocument)
                {
                    TaskDialog.Show("Экспорт NWC", "Экспорт в NWC доступен только для проектов, а не для семейств.");
                    return Result.Cancelled;
                }

                // Экспортёр Navisworks устанавливается отдельно (Navisworks NWC Export Utility)
                if (!OptionalFunctionalityUtils.IsNavisworksExporterAvailable())
                {
                    TaskDialog.Show("Экспорт NWC",
                        "Модуль экспорта Navisworks не установлен.\n" +
                        "Установите «Navisworks NWC Export Utility» для вашей версии Revit.");
                    return Result.Failed;
                }

                // Выбор пути сохранения
                string defaultName = string.IsNullOrEmpty(doc.Title)
                    ? "Model"
                    : Path.GetFileNameWithoutExtension(doc.Title);

                var dialog = new FileSaveDialog("Navisworks (*.nwc)|*.nwc")
                {
                    Title = "Экспорт в Navisworks",
                    InitialFileName = defaultName + ".nwc"
                };

                if (dialog.Show() != ItemSelectionDialogResult.Confirmed)
                    return Result.Cancelled;

                string fullPath = ModelPathUtils.ConvertModelPathToUserVisiblePath(dialog.GetSelectedModelPath());
                string folder = Path.GetDirectoryName(fullPath);
                string fileName = Path.GetFileNameWithoutExtension(fullPath);

                // Настройки экспорта
                var options = new NavisworksExportOptions
                {
                    ExportScope = NavisworksExportScope.Model,
                    ExportLinks = true,
                    ExportRoomGeometry = false,
                    ExportRoomAsAttribute = true,
                    ConvertElementProperties = true,
                    DivideFileIntoLevels = true,
                    ExportElementIds = true,
                    ExportParts = false,
                    ExportUrls = true,
                    FindMissingMaterials = true,
                    Coordinates = NavisworksCoordinates.Shared,
                    Parameters = NavisworksParameters.All
                };

                string scopeText = "вся модель";
                if (doc.ActiveView is View3D view3D && !view3D.IsTemplate)
                {
                    options.ExportScope = NavisworksExportScope.View;
                    options.ViewId = view3D.Id;
                    scopeText = "3D-вид «" + view3D.Name + "»";
                }

                doc.Export(folder, fileName, options);

                string resultPath = Path.Combine(folder, fileName + ".nwc");
                TaskDialog.Show("Экспорт NWC",
                    File.Exists(resultPath)
                        ? "Экспорт завершён (" + scopeText + "):\n" + resultPath
                        : "Экспорт выполнен, но файл не найден:\n" + resultPath);

                return Result.Succeeded;
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                return Result.Cancelled;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return Result.Failed;
            }
        }
    }
}
