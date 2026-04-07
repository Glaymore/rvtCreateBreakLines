using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using rvtCreateBreakLines.Views;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace rvtCreateBreakLines.Models
{
    public class RevitModel
    {
        private UIDocument uidoc = null;
        private Document doc = null;

        private string _commandName;

        private string _breakeLineFamilyName = "011_Линия обрыва";
        private string _breakeLineFamilyPath = @"P:\0000_BIM\06_Библиотека\02_КР\011_Разрывы_и_скобки\011_Линия обрыва.rfa";


        public RevitModel(UIApplication uiapp, string commandName)
        {
            uidoc = uiapp.ActiveUIDocument;
            doc = uidoc.Document;

            _commandName = commandName;
        }


        public bool CheckActiveView()
        {
            View view = doc.ActiveView;

            return view != null && (view is ViewPlan || view is ViewSection);
        }


        public FamilySymbol GetBreakeLineFamily()
        {
            Family breakeLineFamily = new FilteredElementCollector(doc).OfClass(typeof(Family)).Cast<Family>().FirstOrDefault(x => x.Name.Equals(_breakeLineFamilyName));

            if (breakeLineFamily == null)
            {
                if (File.Exists(_breakeLineFamilyPath))
                {
                    if (new ChoiceWindow(_commandName, $"Семейство '{_breakeLineFamilyName}' не найдено!\nЗагрузить из библиотеки?").ShowDialog() == true)
                    {
                        using (Transaction transaction = new Transaction(doc))
                        {
                            transaction.Start("LoadBreakLineFamily");

                            if (!doc.LoadFamily(_breakeLineFamilyPath, out breakeLineFamily))
                            {
                                return null;
                            }
                            transaction.Commit();
                        }
                    }
                    else
                    {
                        return null;
                    }
                }
                else
                {
                    new MessageWindow(_commandName, $"Загрузите семейство '{_breakeLineFamilyName}' из библиотеки!").ShowDialog();

                    return null;
                }
            }

            List<ElementId> familySymbolIds = breakeLineFamily.GetFamilySymbolIds().ToList();

            if (familySymbolIds.Any())
            {
                return doc.GetElement(familySymbolIds.FirstOrDefault()) as FamilySymbol;
            }

            new MessageWindow(_commandName, $"Семейство '{_breakeLineFamilyName}' должно иметь хотя бы один тип!").ShowDialog();

            return null;
        }


        public void CreateBreakLines(FamilySymbol breakeLineFamilySymbol)
        {
            View view = doc.ActiveView;

            List<Curve> curves = new List<Curve>();

            List<Line> lines = new List<Line>();

            List<Curve> intersectingСurves = new List<Curve>();

            double offset = view.Scale * 2 / 304.8;

            Options geomOptions = new Options();

            List<Solid> solids = new List<Solid>();

            string parameterName = string.Empty;

            ElementMulticategoryFilter filter = new ElementMulticategoryFilter(
                new List<BuiltInCategory>()
                {
                    BuiltInCategory.OST_StructuralFoundation,
                    BuiltInCategory.OST_Floors,
                    BuiltInCategory.OST_Walls,
                    BuiltInCategory.OST_StructuralFraming,
                    BuiltInCategory.OST_StructuralColumns,
                    BuiltInCategory.OST_GenericModel
                });

            List<Element> elements = new FilteredElementCollector(doc, view.Id).WherePasses(filter).WhereElementIsNotElementType().ToList();

            IList<CurveLoop> cropBoxCurveLoops = view.GetCropRegionShapeManager().GetCropShape();

            double cropBoxCurveLoopsLength = 0;

            foreach (CurveLoop cropBoxCurveLoop in cropBoxCurveLoops)
            {
                foreach (Curve curve in cropBoxCurveLoop)
                {
                    cropBoxCurveLoopsLength += curve.Length;
                }
            }

            double offsetCurveLoopsLenght = 0;

            foreach (CurveLoop cropBoxCurveLoop in cropBoxCurveLoops)
            {
                CurveLoop curveLoop = CurveLoop.CreateViaOffset(cropBoxCurveLoop, -offset, cropBoxCurveLoop.GetPlane().Normal);

                foreach (Curve curve in curveLoop)
                {
                    offsetCurveLoopsLenght += curve.Length;
                }
                curves.AddRange(curveLoop.Select(c => c as Curve));
            }

            if (offsetCurveLoopsLenght > cropBoxCurveLoopsLength)
            {
                curves.Clear();

                foreach (CurveLoop cropBoxCurveLoop in cropBoxCurveLoops)
                {
                    CurveLoop curveLoop = CurveLoop.CreateViaOffset(cropBoxCurveLoop, offset, cropBoxCurveLoop.GetPlane().Normal);

                    curves.AddRange(curveLoop.Select(c => c as Curve));
                }
            }

            foreach (Element element in elements)
            {
                GeometryElement geometryElement = element.get_Geometry(geomOptions);

                Solid solid = null;

                foreach (GeometryObject geometryObject in geometryElement)
                {
                    if (geometryObject is Solid)
                    {
                        solid = geometryObject as Solid;
                        if (solid != null && solid.Volume > 0)
                        {
                            solids.Add(solid);
                            break;
                        }
                    }
                    else if (geometryObject is GeometryInstance)
                    {
                        GeometryInstance geometryInstance = geometryObject as GeometryInstance;
                        GeometryElement instanceGeometryElement = geometryInstance.GetSymbolGeometry();
                        foreach (GeometryObject instanceGeometryObject in instanceGeometryElement)
                        {
                            if (instanceGeometryObject is Solid)
                            {
                                solid = instanceGeometryObject as Solid;
                                if (solid != null && solid.Volume > 0)
                                {
                                    solids.Add(solid);
                                    break;
                                }
                            }
                        }
                        if (solid != null)
                        {
                            break;
                        }
                    }
                }
            }

            foreach (Solid solid in solids)
            {
                foreach (Curve curve in curves)
                {
                    try
                    {
                        SolidCurveIntersection intersection = solid.IntersectWithCurve(curve, new SolidCurveIntersectionOptions());

                        for (int segment = 0; segment < intersection.SegmentCount; segment++)
                        {
                            intersectingСurves.Add(intersection.GetCurveSegment(segment));
                        }
                    }
                    catch { }
                }
                foreach (Curve intersectingСurve in intersectingСurves)
                {
                    DetailCurve detailCurve = doc.Create.NewDetailCurve(view, intersectingСurve);
                    lines.Add(detailCurve.GeometryCurve as Line);
                    doc.Delete(detailCurve.Id);
                }
            }

            Dictionary<(double, double, double, double), Line> uniqLines = new Dictionary<(double, double, double, double), Line>();

            foreach (Line line in lines)
            {
                var key = (Math.Round(line.GetEndPoint(0).X, 10), Math.Round(line.GetEndPoint(0).Y, 10), Math.Round(line.GetEndPoint(0).Z, 10), Math.Round(line.Length, 10));
                if (!uniqLines.ContainsKey(key))
                {
                    uniqLines[key] = line;
                }
            }

            lines = uniqLines.Values.ToList();

            List<Line> newLines = GetFilteredLines(lines);

            breakeLineFamilySymbol.Activate();

            foreach (Line line in newLines)
            {
                FamilyInstance breakLine = doc.Create.NewFamilyInstance(line, breakeLineFamilySymbol, view);

                if (string.IsNullOrEmpty(parameterName))
                {
                    ParameterMap parameters = breakLine.ParametersMap;

                    foreach (Parameter parameter in parameters)
                    {
                        if (!parameter.IsReadOnly && parameter.Definition.Name.Contains("лубина"))
                        {
                            parameterName = parameter.Definition.Name;
                            break;
                        }
                    }
                }
                breakLine?.LookupParameter(parameterName)?.Set(offset + 50 / 304.8);
            }
        }


        private List<Line> GetFilteredLines(List<Line> lines)
        {
            List<Line> result = new List<Line>();
            while (lines.Count > 0)
            {
                Line currentLine = lines[0];
                lines.RemoveAt(0);

                bool merged;
                do
                {
                    merged = false;
                    for (int i = 0; i < lines.Count; i++)
                    {
                        SetComparisonResult setComparisonResult = currentLine.Intersect(lines[i]);

                        if (setComparisonResult == SetComparisonResult.Subset)
                        {
                            if (currentLine.GetEndPoint(1).IsAlmostEqualTo(lines[i].GetEndPoint(0)))
                            {
                                currentLine = Line.CreateBound(currentLine.GetEndPoint(0), lines[i].GetEndPoint(1));
                                lines.RemoveAt(i);
                                merged = true;
                                break;
                            }
                            else if (currentLine.GetEndPoint(0).IsAlmostEqualTo(lines[i].GetEndPoint(1)))
                            {
                                currentLine = Line.CreateBound(lines[i].GetEndPoint(0), currentLine.GetEndPoint(1));
                                lines.RemoveAt(i);
                                merged = true;
                                break;
                            }
                            else if (currentLine.GetEndPoint(1).IsAlmostEqualTo(lines[i].GetEndPoint(1)))
                            {
                                currentLine = Line.CreateBound(currentLine.GetEndPoint(0), lines[i].GetEndPoint(0));
                                lines.RemoveAt(i);
                                merged = true;
                                break;
                            }
                            else if (currentLine.GetEndPoint(0).IsAlmostEqualTo(lines[i].GetEndPoint(0)))
                            {
                                currentLine = Line.CreateBound(currentLine.GetEndPoint(1), lines[i].GetEndPoint(1));
                                lines.RemoveAt(i);
                                merged = true;
                                break;
                            }
                        }
                        else if (setComparisonResult == SetComparisonResult.Equal)
                        {
                            if (currentLine.Length < lines[i].Length)
                            {
                                currentLine = lines[i];
                                lines.RemoveAt(i);
                                merged = true;
                                break;
                            }
                            else
                            {
                                lines.RemoveAt(i);
                                merged = true;
                                break;
                            }
                        }
                    }
                } while (merged);

                result.Add(currentLine);
            }
            return result;
        }
    }
}

