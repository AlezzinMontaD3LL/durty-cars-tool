using System.IO.Compression;
using System.Xml.Linq;
using DurtyCarsTool.Core.Models;
using DurtyCarsTool.Core.Services;

var failures = new List<string>();
var root = Path.Combine(Path.GetTempPath(), "durtycars_tests_" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(root);

void Check(bool condition, string message)
{
    if (!condition)
    {
        failures.Add(message);
        Console.WriteLine("FALLO: " + message);
    }
    else
    {
        Console.WriteLine("OK: " + message);
    }
}

string NewCase(string name)
{
    var dir = Path.Combine(root, name);
    Directory.CreateDirectory(dir);
    return dir;
}

void Write(string dir, string name, string content = "fake")
{
    File.WriteAllText(Path.Combine(dir, name), content);
}

PackProject ScanProject(string sourceDir)
{
    var scan = FileScanner.Scan(new[] { sourceDir });
    var project = new PackProject { ResourceName = "test_pack" };
    ProjectSynchronizer.AddScannedFiles(project, scan.Accepted);
    return project;
}

try
{
    var case1 = NewCase("grouping");
    Write(case1, "adder.yft");
    Write(case1, "adder_hi.yft");
    Write(case1, "adder.ytd");
    Write(case1, "adder_sign_1.ytd");
    Write(case1, "adder_bumper.ydr");
    Write(case1, "police.yft");
    Write(case1, "police_hi.yft");
    Write(case1, "police.ytd");
    Write(case1, "shared.ytd");

    var project = ScanProject(case1);
    Check(project.Vehicles.Count == 2, "detecta 2 vehículos");
    var adder = project.Vehicles.Single(v => v.SpawnCode == "adder");
    var police = project.Vehicles.Single(v => v.SpawnCode == "police");
    Check(adder.Files.Count == 5, "adder agrupa 5 archivos");
    Check(police.Files.Count == 3, "police agrupa 3 archivos");
    Check(project.ExtraFiles.Count == 1 && project.ExtraFiles[0].FileName == "shared.ytd", "archivo compartido queda como extra");
    Check(adder.HasMainModel && adder.HasMainTexture, "adder tiene modelo y textura principal");

    var case2 = NewCase("build_rename");
    foreach (var name in new[] { "adder.yft", "adder_hi.yft", "adder.ytd", "adder_sign_1.ytd", "adder_bumper.ydr" })
    {
        Write(case2, name);
    }

    var renameProject = ScanProject(case2);
    var renameVehicle = renameProject.Vehicles.Single();
    renameVehicle.SpawnCode = "mi_auto";
    renameVehicle.DisplayName = "Mi Auto";
    renameVehicle.Make = "Durty";
    var out2 = Path.Combine(case2, "out");
    var options = new BuildOptions { OutputDirectory = out2, Overwrite = true };
    var result = new ResourceBuilder().Build(renameProject, options);
    Check(result.Success, "build con rename exitoso: " + string.Join(" | ", result.Errors));

    var resource2 = Path.Combine(out2, "test_pack");
    Check(File.Exists(Path.Combine(resource2, "stream", "mi_auto.yft")), "renombra yft principal");
    Check(File.Exists(Path.Combine(resource2, "stream", "mi_auto_hi.yft")), "renombra yft _hi");
    Check(File.Exists(Path.Combine(resource2, "stream", "mi_auto.ytd")), "renombra ytd principal");
    Check(File.Exists(Path.Combine(resource2, "stream", "adder_sign_1.ytd")), "mantiene livery ytd");
    Check(File.Exists(Path.Combine(resource2, "data", "vehicles.meta")), "genera vehicles.meta");
    Check(File.Exists(Path.Combine(resource2, "data", "carvariations.meta")), "genera carvariations.meta");
    Check(File.Exists(Path.Combine(resource2, "data", "handling.meta")), "genera handling.meta");
    Check(File.Exists(Path.Combine(resource2, "vehicle_names.lua")), "genera vehicle_names.lua");
    Check(File.Exists(Path.Combine(resource2, "fxmanifest.lua")), "genera fxmanifest.lua");

    var vehiclesXml = XDocument.Load(Path.Combine(resource2, "data", "vehicles.meta"));
    var modelName = vehiclesXml.Descendants("modelName").Select(x => x.Value).Single();
    var handlingId = vehiclesXml.Descendants("handlingId").Select(x => x.Value).Single();
    Check(modelName == "mi_auto", "vehicles.meta usa el nuevo spawn");
    Check(handlingId == "MI_AUTO", "vehicles.meta usa handling coherente");

    var variationsXml = XDocument.Load(Path.Combine(resource2, "data", "carvariations.meta"));
    Check(variationsXml.Descendants("modelName").Select(x => x.Value).Single() == "mi_auto", "carvariations usa el nuevo spawn");

    var handlingXml = XDocument.Load(Path.Combine(resource2, "data", "handling.meta"));
    Check(handlingXml.Descendants("handlingName").Select(x => x.Value).Single() == "MI_AUTO", "handling usa el nuevo spawn");

    var namesLua = File.ReadAllText(Path.Combine(resource2, "vehicle_names.lua"));
    Check(namesLua.Contains("AddTextEntry('MI_AUTO', 'Mi Auto')"), "vehicle_names incluye nombre visible");
    var manifest = File.ReadAllText(Path.Combine(resource2, "fxmanifest.lua"));
    Check(manifest.Contains("data_file 'VEHICLE_METADATA_FILE' 'data/vehicles.meta'"), "fxmanifest registra vehicles.meta");
    Check(manifest.Contains("client_script 'vehicle_names.lua'"), "fxmanifest incluye vehicle_names.lua");

    var case3 = NewCase("uploaded_metas");
    Write(case3, "adder.yft");
    Write(case3, "adder_hi.yft");
    Write(case3, "adder.ytd");
    Write(case3, "vehicles.meta", "<?xml version=\"1.0\"?><CVehicleModelInfo__InitDataList><InitDatas><Item><modelName>adder</modelName></Item></InitDatas></CVehicleModelInfo__InitDataList>");
    Write(case3, "handling.meta", "<?xml version=\"1.0\"?><CHandlingDataMgr><HandlingData><Item type=\"CHandlingData\"><handlingName>CUSTOM_HANDLING</handlingName></Item></HandlingData></CHandlingDataMgr>");
    Write(case3, "carcols.meta", "<?xml version=\"1.0\"?><CVehicleModelInfoVarGlobal><Kits><Item><kitName>adder_kit</kitName></Item></Kits></CVehicleModelInfoVarGlobal>");

    var metaProject = ScanProject(case3);
    var out3 = Path.Combine(case3, "out");
    var metaResult = new ResourceBuilder().Build(metaProject, new BuildOptions { OutputDirectory = out3, Overwrite = true });
    Check(metaResult.Success, "build con metas propios exitoso: " + string.Join(" | ", metaResult.Errors));
    var resource3 = Path.Combine(out3, "test_pack");
    Check(File.Exists(Path.Combine(resource3, "data", "vehicles.meta")), "copia vehicles.meta propio");
    Check(File.Exists(Path.Combine(resource3, "data", "handling.meta")), "copia handling.meta propio");
    Check(!File.Exists(Path.Combine(resource3, "data", "handling_2.meta")), "no genera handling duplicado");
    var generatedVariations = XDocument.Load(Path.Combine(resource3, "data", "carvariations.meta"));
    Check(generatedVariations.Descendants("Item").Any(x => x.Value.Trim() == "adder_kit"), "carvariations generado usa kit del carcols");

    var case4 = NewCase("zip");
    Write(case4, "car.yft");
    Write(case4, "car.ytd");
    var zipProject = ScanProject(case4);
    var out4 = Path.Combine(case4, "out");
    var zipResult = new ResourceBuilder().Build(zipProject, new BuildOptions { OutputDirectory = out4, Overwrite = true, CreateZip = true });
    Check(zipResult.Success, "build con zip exitoso: " + string.Join(" | ", zipResult.Errors));
    var zipPath = Path.Combine(out4, "test_pack.zip");
    Check(File.Exists(zipPath), "crea archivo zip");
    using (var zip = ZipFile.OpenRead(zipPath))
    {
        Check(zip.Entries.Any(e => e.FullName == "test_pack/fxmanifest.lua"), "zip contiene carpeta del recurso");
    }

    var case5 = NewCase("project_store");
    Write(case5, "car.yft");
    Write(case5, "car.ytd");
    var storeProject = ScanProject(case5);
    storeProject.Vehicles[0].DisplayName = "Mi Coche";
    var projectFile = Path.Combine(case5, "test.durtycars");
    ProjectStore.Save(storeProject, projectFile);
    var loaded = ProjectStore.Load(projectFile);
    Check(loaded.Vehicles.Count == 1 && loaded.Vehicles[0].DisplayName == "Mi Coche", "guarda y carga proyecto");

    var case6 = NewCase("duplicates");
    Write(case6, "car.yft");
    Write(case6, "car.ytd");
    var dupProject = ScanProject(case6);
    dupProject.ExtraFiles.Add(PackFile.FromPath(Path.Combine(case6, "car.ytd")));
    var dupValidation = new ResourceBuilder().Validate(dupProject, new BuildOptions { OutputDirectory = Path.Combine(case6, "out"), Overwrite = true });
    Check(!dupValidation.IsValid, "detecta nombre duplicado en stream");

    var case7 = NewCase("rename_with_meta");
    Write(case7, "car.yft");
    Write(case7, "car.ytd");
    Write(case7, "vehicles.meta", "<?xml version=\"1.0\"?><CVehicleModelInfo__InitDataList><InitDatas><Item><modelName>car</modelName></Item></InitDatas></CVehicleModelInfo__InitDataList>");
    var lockedProject = ScanProject(case7);
    lockedProject.Vehicles[0].SpawnCode = "other";
    var lockedValidation = new ResourceBuilder().Validate(lockedProject, new BuildOptions { OutputDirectory = Path.Combine(case7, "out"), Overwrite = true });
    Check(!lockedValidation.IsValid, "bloquea rename cuando hay vehicles.meta propio");

    var case8 = NewCase("parts_same_folder");
    Write(case8, "car.yft");
    Write(case8, "car_hi.yft");
    Write(case8, "car.ytd");
    Write(case8, "bumper_1.yft");
    Write(case8, "spoiler_2.yft");
    Write(case8, "wheel.ydr");
    var partsProject = ScanProject(case8);
    Check(partsProject.Vehicles.Count == 1, "las partes de carrocería no se detectan como vehículos");
    Check(partsProject.Vehicles[0].Files.Count == 6, "las partes quedan dentro del vehículo principal");

    var case9 = NewCase("two_cars_with_parts");
    Write(case9, "car_a.yft");
    Write(case9, "car_a.ytd");
    Write(case9, "car_b.yft");
    Write(case9, "car_b.ytd");
    Write(case9, "bumper_1.yft");
    var twoCarsProject = ScanProject(case9);
    Check(twoCarsProject.Vehicles.Count == 2, "mantiene dos vehículos cuando la carpeta tiene dos texturas principales");
    Check(twoCarsProject.ExtraFiles.Any(f => f.FileName == "bumper_1.yft"), "la parte ambigua queda como archivo extra");

    var case10 = NewCase("motorcycle_detection");
    foreach (var name in new[]
             {
                 "policeb1.yft", "policeb1.ytd",
                 "policeb2.yft", "policeb2.ytd",
                 "bati.yft", "bati.ytd",
                 "sanchez.yft", "sanchez.ytd",
                 "adder.yft", "adder.ytd",
                 "sultanrs.yft", "sultanrs.ytd"
             })
    {
        Write(case10, name);
    }

    var motoProject = ScanProject(case10);
    var policeb1 = motoProject.Vehicles.Single(v => v.SpawnCode == "policeb1");
    var policeb2 = motoProject.Vehicles.Single(v => v.SpawnCode == "policeb2");
    var bati = motoProject.Vehicles.Single(v => v.SpawnCode == "bati");
    var sanchez = motoProject.Vehicles.Single(v => v.SpawnCode == "sanchez");
    var adderCar = motoProject.Vehicles.Single(v => v.SpawnCode == "adder");
    var sultanCar = motoProject.Vehicles.Single(v => v.SpawnCode == "sultanrs");

    Check(policeb1.VehicleType == "VEHICLE_TYPE_BIKE", "detecta policeb1 como moto");
    Check(policeb1.VehicleClass == "VC_EMERGENCY", "policeb1 queda en emergencia");
    Check(policeb1.Layout == "LAYOUT_BIKE_SPORT", "policeb1 usa layout de moto sport");
    Check(policeb1.AudioHash == "POLICEB", "policeb1 usa audio POLICEB");
    Check(policeb2.VehicleType == "VEHICLE_TYPE_BIKE", "detecta policeb2 como moto");
    Check(policeb2.Layout == "LAYOUT_BIKE_DIRT", "policeb2 usa layout de moto dirt");
    Check(bati.VehicleType == "VEHICLE_TYPE_BIKE" && bati.VehicleClass == "VC_MOTORCYCLE", "detecta bati como moto de calle");
    Check(bati.Layout == "LAYOUT_BIKE_SPORT" && bati.AudioHash == "BATI", "bati usa layout y audio sport");
    Check(sanchez.VehicleType == "VEHICLE_TYPE_BIKE" && sanchez.Layout == "LAYOUT_BIKE_DIRT", "detecta sanchez como moto dirt");
    Check(sanchez.AudioHash == "BF400", "sanchez usa audio de moto dirt");
    Check(adderCar.VehicleType == "VEHICLE_TYPE_CAR", "adder sigue siendo coche");
    Check(sultanCar.VehicleType == "VEHICLE_TYPE_CAR", "sultanrs no se confunde con moto");

    var out10 = Path.Combine(case10, "out");
    var motoResult = new ResourceBuilder().Build(motoProject, new BuildOptions { OutputDirectory = out10, Overwrite = true });
    Check(motoResult.Success, "build de motos exitoso: " + string.Join(" | ", motoResult.Errors));
    var resource10 = Path.Combine(out10, "test_pack");

    var motoVehiclesXml = XDocument.Load(Path.Combine(resource10, "data", "vehicles.meta"));
    var policeb1Item = motoVehiclesXml.Descendants("Item")
        .Single(x => x.Element("modelName")?.Value == "policeb1");
    Check(policeb1Item.Element("type")?.Value == "VEHICLE_TYPE_BIKE", "vehicles.meta marca policeb1 como BIKE");
    Check(policeb1Item.Element("layout")?.Value == "LAYOUT_BIKE_SPORT", "vehicles.meta usa layout de moto");
    Check(policeb1Item.Element("wheelType")?.Value == "VWT_BIKE", "vehicles.meta usa ruedas de moto");
    Check(policeb1Item.Element("cameraName")?.Value == "FOLLOW_UPRIGHT_BIKE_CAMERA", "vehicles.meta usa cámara de moto");
    Check(motoVehiclesXml.Descendants("txdRelationships").Descendants("child").Any(x => x.Value == "policeb1"),
        "vehicles.meta registra el interior de la moto");

    var motoHandlingXml = XDocument.Load(Path.Combine(resource10, "data", "handling.meta"));
    var policeb1Handling = motoHandlingXml.Descendants("Item")
        .Single(x => x.Element("handlingName")?.Value == "POLICEB1");
    Check(policeb1Handling.Elements("SubHandlingData").Elements("Item")
            .Any(x => (string?)x.Attribute("type") == "CBikeHandlingData"),
        "handling de policeb1 usa CBikeHandlingData");
    Check(!policeb1Handling.Descendants().Any(x => (string?)x.Attribute("type") == "CCarHandlingData"),
        "handling de policeb1 no usa CCarHandlingData");
    var sanchezHandling = motoHandlingXml.Descendants("Item")
        .Single(x => x.Element("handlingName")?.Value == "SANCHEZ");
    Check(sanchezHandling.Elements("SubHandlingData").Elements("Item")
            .Any(x => (string?)x.Attribute("type") == "CBikeHandlingData"),
        "handling de sanchez usa CBikeHandlingData");
    var adderHandling = motoHandlingXml.Descendants("Item")
        .Single(x => x.Element("handlingName")?.Value == "ADDER");
    Check(adderHandling.Elements("SubHandlingData").Elements("Item")
            .Any(x => (string?)x.Attribute("type") == "CCarHandlingData"),
        "handling de coche conserva CCarHandlingData");
}
catch (Exception ex)
{
    failures.Add("Excepción: " + ex);
    Console.WriteLine(ex);
}
finally
{
    try { Directory.Delete(root, true); } catch { }
}

Console.WriteLine();
Console.WriteLine(failures.Count == 0 ? "TODAS LAS PRUEBAS PASARON" : $"{failures.Count} PRUEBA(S) FALLARON");
return failures.Count == 0 ? 0 : 1;
