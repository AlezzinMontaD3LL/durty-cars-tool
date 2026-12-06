using System.Text;
using DurtyCarsTool.Core.Models;

namespace DurtyCarsTool.Core.Services;

public sealed record MetaOutput(string RelativePath, MetaKind Kind);

public static class MetaGenerator
{
    public static string GenerateVehiclesMeta(IEnumerable<VehicleEntry> vehicles, MetaInspection inspection, bool includeVehicleNames)
    {
        var items = new StringBuilder();
        var relationshipChildren = new StringBuilder();

        foreach (var vehicle in vehicles)
        {
            var handlingId = MetaInspector.ResolveHandlingId(vehicle, inspection);
            var gameName = includeVehicleNames ? NameUtils.GxtKey(vehicle.SpawnCode) : NameUtils.GxtKey(vehicle.AudioHash);
            var make = NameUtils.GxtKey(vehicle.Make);
            var audio = NameUtils.GxtKey(vehicle.AudioHash);
            var layout = string.IsNullOrWhiteSpace(vehicle.Layout) ? "LAYOUT_STANDARD" : vehicle.Layout.Trim();
            var type = string.IsNullOrWhiteSpace(vehicle.VehicleType) ? "VEHICLE_TYPE_CAR" : vehicle.VehicleType.Trim();
            var vehicleClass = string.IsNullOrWhiteSpace(vehicle.VehicleClass) ? "VC_SPORT" : vehicle.VehicleClass.Trim();
            var isBike = string.Equals(type, "VEHICLE_TYPE_BIKE", StringComparison.OrdinalIgnoreCase);
            var isDirtBike = isBike && NameUtils.IsDirtBike(vehicle.SpawnCode);
            var isPoliceBike = isBike && NameUtils.IsPoliceBike(vehicle.SpawnCode);

            var cover = isPoliceBike ? "POLICEB_COVER_OFFSET_INFO"
                : isDirtBike ? "BF400_COVER_OFFSET_INFO"
                : isBike ? "BIKE_COVER_OFFSET_INFO"
                : "STANDARD_COVER_OFFSET_INFO";

            var povTuning = isPoliceBike ? "POLICEB_POV_TUNING"
                : isDirtBike ? "SANCHEZ_POV_TUNING"
                : isBike ? "BATI_POV_TUNING"
                : string.Empty;

            var povCamera = isPoliceBike ? "BIKE_POLICEB_POV_CAMERA"
                : isDirtBike ? "BIKE_BF400_POV_CAMERA"
                : isBike ? "BIKE_BATI_POV_CAMERA"
                : "DEFAULT_POV_CAMERA_VEHICLE";

            var flags = isPoliceBike
                ? "FLAG_NO_BOOT FLAG_LAW_ENFORCEMENT FLAG_NO_RESPRAY FLAG_HAS_LIVERY FLAG_IGNORE_ON_SIDE_CHECK FLAG_DONT_SPAWN_IN_CARGEN FLAG_HEADLIGHTS_USE_ACTUAL_BONE_POS FLAG_BIKE_CLAMP_PICKUP_LEAN_RATE FLAG_REPORT_CRIME_IF_STANDING_ON"
                : isDirtBike
                    ? "FLAG_NO_BOOT FLAG_IGNORE_ON_SIDE_CHECK FLAG_IS_OFFROAD_VEHICLE FLAG_HEADLIGHTS_USE_ACTUAL_BONE_POS FLAG_DONT_SPAWN_IN_CARGEN"
                    : isBike
                        ? "FLAG_NO_BOOT FLAG_IGNORE_ON_SIDE_CHECK FLAG_HEADLIGHTS_USE_ACTUAL_BONE_POS FLAG_DONT_SPAWN_IN_CARGEN"
                        : "FLAG_HAS_INTERIOR_EXTRAS FLAG_CAN_HAVE_NEONS";

            var firstPersonDriveby = isBike
                ? "<firstPersonDrivebyData>\n        <Item>" + (isDirtBike ? "BIKE_BF400_FRONT" : "BIKE_HAKUCHOU_FRONT") + "</Item>\n        <Item>BIKE_DAEMON_REAR</Item>\n      </firstPersonDrivebyData>"
                : string.Empty;

            var cinematicParts = isBike
                ? "        <Item>WHEEL_REAR_LEFT_CAMERA</Item>\n        <Item>WHEEL_REAR_RIGHT_CAMERA</Item>"
                : "        <Item>WHEEL_FRONT_RIGHT_CAMERA</Item>\n        <Item>WHEEL_FRONT_LEFT_CAMERA</Item>\n        <Item>WHEEL_REAR_RIGHT_CAMERA</Item>\n        <Item>WHEEL_REAR_LEFT_CAMERA</Item>";

            var item = VehicleItemTemplate
                .Replace("{{MODEL}}", NameUtils.EscapeXml(vehicle.SpawnCode))
                .Replace("{{HANDLING}}", NameUtils.EscapeXml(handlingId))
                .Replace("{{GAMENAME}}", NameUtils.EscapeXml(gameName))
                .Replace("{{MAKE}}", NameUtils.EscapeXml(make))
                .Replace("{{AUDIO}}", NameUtils.EscapeXml(audio))
                .Replace("{{LAYOUT}}", NameUtils.EscapeXml(layout))
                .Replace("{{TYPE}}", NameUtils.EscapeXml(type))
                .Replace("{{CLASS}}", NameUtils.EscapeXml(vehicleClass))
                .Replace("{{COVER}}", cover)
                .Replace("{{POVTUNING}}", string.IsNullOrEmpty(povTuning) ? string.Empty : $"<POVTuningInfo>{povTuning}</POVTuningInfo>")
                .Replace("{{CAMERA}}", isBike ? "FOLLOW_UPRIGHT_BIKE_CAMERA" : "DEFAULT_FOLLOW_VEHICLE_CAMERA")
                .Replace("{{AIMCAMERA}}", isBike ? "BIKE_AIM_CAMERA" : "DEFAULT_THIRD_PERSON_VEHICLE_AIM_CAMERA")
                .Replace("{{BONNETCAMERA}}", isBike ? povCamera : "VEHICLE_BONNET_CAMERA")
                .Replace("{{POVCAMERA}}", povCamera)
                .Replace("{{VFX}}", isBike ? "VFXVEHICLEINFO_MOTORBIKE_GENERIC" : "VFXVEHICLEINFO_CAR_GENERIC")
                .Replace("{{ALLOWPRETEND}}", isBike ? "false" : "true")
                .Replace("{{WHEELSCALE}}", isBike ? "0.250000" : "0.300000")
                .Replace("{{STEERWHEELMULT}}", isBike ? "0.600000" : "1.000000")
                .Replace("{{MINSEATHEIGHT}}", isBike ? "10" : "0.784")
                .Replace("{{FLAGS}}", flags)
                .Replace("{{PLATE}}", isBike ? "VPT_BACK_PLATES" : "VPT_FRONT_AND_BACK_PLATES")
                .Replace("{{DASHBOARD}}", isBike ? "VDT_SPORTBK" : "VDT_GAME")
                .Replace("{{WHEEL}}", isBike ? "VWT_BIKE" : "VWT_SPORT")
                .Replace("{{NMBRACE}}", isBike ? "<NmBraceOverrideSet>Bike</NmBraceOverrideSet>" : string.Empty)
                .Replace("{{FIRSTPERSONDRIVEBY}}", firstPersonDriveby)
                .Replace("{{CINEMATICPARTS}}", cinematicParts);

            items.AppendLine(item);

            if (isBike)
            {
                relationshipChildren.AppendLine("    <Item>");
                relationshipChildren.AppendLine("      <parent>vehicles_sportbk_interior</parent>");
                relationshipChildren.AppendLine($"      <child>{NameUtils.EscapeXml(vehicle.SpawnCode)}</child>");
                relationshipChildren.AppendLine("    </Item>");
            }
        }

        var relationships = relationshipChildren.Length == 0
            ? string.Empty
            : "  <txdRelationships>\n" + relationshipChildren.ToString().TrimEnd() + "\n  </txdRelationships>";

        return VehiclesMetaTemplate
            .Replace("{{ITEMS}}", items.ToString().TrimEnd())
            .Replace("{{TXDRELATIONSHIPS}}", relationships);
    }

    public static string GenerateCarVariationsMeta(IEnumerable<VehicleEntry> vehicles, MetaInspection inspection)
    {
        var vehicleList = vehicles.ToList();
        var items = new StringBuilder();

        foreach (var vehicle in vehicleList)
        {
            var kits = MetaInspector.ResolveKits(vehicle, inspection, vehicleList.Count);
            var kitsXml = kits.Count == 0
                ? "      <kits />"
                : "      <kits>\n" + string.Join("\n", kits.Select(k => $"        <Item>{NameUtils.EscapeXml(k)}</Item>")) + "\n      </kits>";

            var item = CarVariationItemTemplate
                .Replace("{{MODEL}}", NameUtils.EscapeXml(vehicle.SpawnCode))
                .Replace("{{KITS}}", kitsXml);

            items.AppendLine(item);
        }

        return CarVariationsTemplate.Replace("{{ITEMS}}", items.ToString().TrimEnd());
    }

    public static string GenerateHandlingMeta(IEnumerable<VehicleEntry> vehicles, MetaInspection inspection)
    {
        var items = new StringBuilder();
        foreach (var vehicle in vehicles)
        {
            var handlingId = MetaInspector.ResolveHandlingId(vehicle, inspection);
            var item = ResolveHandlingTemplate(vehicle).Replace("{{HANDLING}}", NameUtils.EscapeXml(handlingId));
            items.AppendLine(item);
        }

        return HandlingTemplate.Replace("{{ITEMS}}", items.ToString().TrimEnd());
    }

    private static string ResolveHandlingTemplate(VehicleEntry vehicle)
    {
        if (!string.Equals(vehicle.VehicleType?.Trim(), "VEHICLE_TYPE_BIKE", StringComparison.OrdinalIgnoreCase))
        {
            return CarHandlingItemTemplate;
        }

        if (NameUtils.IsDirtBike(vehicle.SpawnCode))
        {
            return DirtBikeHandlingItemTemplate;
        }

        return NameUtils.IsPoliceBike(vehicle.SpawnCode) ? PoliceBikeHandlingItemTemplate : BikeHandlingItemTemplate;
    }

    public static string GenerateVehicleNamesLua(IEnumerable<VehicleEntry> vehicles)
    {
        var entries = new List<(string Key, string Label)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var vehicle in vehicles)
        {
            var key = NameUtils.GxtKey(vehicle.SpawnCode);
            if (seen.Add(key))
            {
                entries.Add((key, string.IsNullOrWhiteSpace(vehicle.DisplayName) ? NameUtils.Humanize(vehicle.SpawnCode) : vehicle.DisplayName.Trim()));
            }

            var makeKey = NameUtils.GxtKey(vehicle.Make);
            if (seen.Add(makeKey))
            {
                entries.Add((makeKey, string.IsNullOrWhiteSpace(vehicle.Make) ? "Durty" : vehicle.Make.Trim()));
            }
        }

        var builder = new StringBuilder();
        builder.AppendLine("-- Generado por Durty Cars Tool");
        builder.AppendLine("Citizen.CreateThread(function()");
        foreach (var (key, label) in entries)
        {
            builder.AppendLine($"    AddTextEntry('{NameUtils.EscapeLua(key)}', '{NameUtils.EscapeLua(label)}')");
        }

        builder.AppendLine("end)");
        return builder.ToString();
    }

    public static string GenerateFxManifest(
        string resourceName,
        string author,
        string description,
        IReadOnlyList<MetaOutput> metaOutputs,
        IReadOnlyList<string> audioPaths,
        bool includeVehicleNames)
    {
        var orderedMetas = metaOutputs
            .OrderBy(m => MetaCatalog.LoadOrder(m.Kind))
            .ThenBy(m => m.RelativePath, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var builder = new StringBuilder();
        builder.AppendLine("fx_version 'cerulean'");
        builder.AppendLine("game 'gta5'");
        builder.AppendLine();
        builder.AppendLine($"author '{NameUtils.EscapeLua(author)}'");
        builder.AppendLine($"description '{NameUtils.EscapeLua(description)}'");
        builder.AppendLine("version '1.0.0'");
        builder.AppendLine();

        var files = orderedMetas.Select(m => m.RelativePath)
            .Concat(audioPaths)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (files.Count > 0)
        {
            builder.AppendLine("files {");
            foreach (var file in files)
            {
                builder.AppendLine($"    '{NameUtils.EscapeLua(file)}',");
            }

            builder.AppendLine("}");
            builder.AppendLine();
        }

        foreach (var meta in orderedMetas)
        {
            var dataFileType = MetaCatalog.DataFileType(meta.Kind);
            if (dataFileType is not null)
            {
                builder.AppendLine($"data_file '{dataFileType}' '{NameUtils.EscapeLua(meta.RelativePath)}'");
            }
        }

        var hasDataFiles = orderedMetas.Any(m => MetaCatalog.DataFileType(m.Kind) is not null);
        foreach (var audio in audioPaths)
        {
            var name = Path.GetFileName(audio).ToLowerInvariant();
            if (name.EndsWith("_game.dat", StringComparison.Ordinal))
            {
                builder.AppendLine($"data_file 'AUDIO_GAMEDATA' '{NameUtils.EscapeLua(audio)}'");
                hasDataFiles = true;
            }
            else if (name.EndsWith("_sounds.dat", StringComparison.Ordinal))
            {
                builder.AppendLine($"data_file 'AUDIO_SOUNDDATA' '{NameUtils.EscapeLua(audio)}'");
                hasDataFiles = true;
            }
        }

        if (hasDataFiles)
        {
            builder.AppendLine();
        }

        if (includeVehicleNames)
        {
            builder.AppendLine("client_script 'vehicle_names.lua'");
        }

        return builder.ToString();
    }

    public static string GenerateReadme(string resourceName, IEnumerable<VehicleEntry> vehicles)
    {
        var builder = new StringBuilder();
        builder.AppendLine($"# {resourceName}");
        builder.AppendLine();
        builder.AppendLine("Recurso vehicular generado con **Durty Cars Tool**.");
        builder.AppendLine();
        builder.AppendLine("## Vehículos");
        builder.AppendLine();
        builder.AppendLine("| Spawn | Nombre | Archivos |");
        builder.AppendLine("| --- | --- | --- |");
        foreach (var vehicle in vehicles)
        {
            var name = string.IsNullOrWhiteSpace(vehicle.DisplayName) ? NameUtils.Humanize(vehicle.SpawnCode) : vehicle.DisplayName;
            builder.AppendLine($"| `{vehicle.SpawnCode}` | {name.Replace("|", "\\|")} | {vehicle.FileCount} |");
        }

        builder.AppendLine();
        builder.AppendLine("## Instalación");
        builder.AppendLine();
        builder.AppendLine($"1. Copia la carpeta `{resourceName}` dentro de `resources/`.");
        builder.AppendLine($"2. Agrega `ensure {resourceName}` a tu `server.cfg`.");
        builder.AppendLine($"3. Reinicia el servidor y usa `/car {vehicles.FirstOrDefault()?.SpawnCode ?? "modelo"}`.");
        builder.AppendLine();
        builder.AppendLine("## Notas");
        builder.AppendLine();
        builder.AppendLine("- Los archivos `.meta` generados son plantillas. Si el mod original incluye sus propios metas, agrégalos al proyecto para conservar tuning, handling y calcomanías.");
        builder.AppendLine("- El handling generado es específico para coches o motos según el tipo del vehículo. Para barcos, aviones o vehículos especiales usa el handling.meta del mod.");
        return builder.ToString();
    }

    private const string VehiclesMetaTemplate = """
<?xml version="1.0" encoding="UTF-8"?>
<CVehicleModelInfo__InitDataList>
  <residentTxd>vehshare</residentTxd>
  <residentAnims />
  <InitDatas>
{{ITEMS}}
  </InitDatas>
{{TXDRELATIONSHIPS}}
</CVehicleModelInfo__InitDataList>
""";

    private const string VehicleItemTemplate = """
    <Item>
      <modelName>{{MODEL}}</modelName>
      <txdName>{{MODEL}}</txdName>
      <handlingId>{{HANDLING}}</handlingId>
      <gameName>{{GAMENAME}}</gameName>
      <vehicleMakeName>{{MAKE}}</vehicleMakeName>
      <expressionDictName>null</expressionDictName>
      <expressionName>null</expressionName>
      <animConvRoofDictName>null</animConvRoofDictName>
      <animConvRoofName>null</animConvRoofName>
      <animConvRoofWindowsAffected />
      <ptfxAssetName>null</ptfxAssetName>
      <audioNameHash>{{AUDIO}}</audioNameHash>
      <layout>{{LAYOUT}}</layout>
      <coverBoundOffsets>{{COVER}}</coverBoundOffsets>
      {{POVTUNING}}
      <explosionInfo>EXPLOSION_INFO_DEFAULT</explosionInfo>
      <scenarioLayout />
      <cameraName>{{CAMERA}}</cameraName>
      <aimCameraName>{{AIMCAMERA}}</aimCameraName>
      <bonnetCameraName>{{BONNETCAMERA}}</bonnetCameraName>
      <povCameraName>{{POVCAMERA}}</povCameraName>
      <FirstPersonDriveByIKOffset x="0.000000" y="-0.050000" z="-0.020000" />
      <FirstPersonDriveByUnarmedIKOffset x="0.000000" y="0.000000" z="0.000000" />
      <FirstPersonProjectileDriveByIKOffset x="0.000000" y="0.000000" z="0.000000" />
      <FirstPersonProjectileDriveByPassengerIKOffset x="0.000000" y="0.000000" z="0.000000" />
      <FirstPersonProjectileDriveByRearLeftIKOffset x="0.000000" y="0.000000" z="0.000000" />
      <FirstPersonProjectileDriveByRearRightIKOffset x="0.000000" y="0.000000" z="0.000000" />
      <FirstPersonDriveByLeftPassengerIKOffset x="0.000000" y="0.000000" z="0.000000" />
      <FirstPersonDriveByRightPassengerIKOffset x="0.000000" y="0.000000" z="0.000000" />
      <FirstPersonDriveByRightRearPassengerIKOffset x="0.000000" y="0.000000" z="0.000000" />
      <FirstPersonDriveByLeftPassengerUnarmedIKOffset x="0.000000" y="0.000000" z="0.000000" />
      <FirstPersonDriveByRightPassengerUnarmedIKOffset x="0.000000" y="0.000000" z="0.000000" />
      <FirstPersonMobilePhoneOffset x="0.146000" y="0.196000" z="0.539000" />
      <FirstPersonPassengerMobilePhoneOffset x="0.136000" y="0.223000" z="0.425000" />
      <PovCameraOffset x="0.000000" y="-0.230000" z="0.580000" />
      <PovCameraVerticalAdjustmentForRollCage value="0.000000" />
      <PovPassengerCameraOffset x="0.000000" y="0.000000" z="0.000000" />
      <PovRearPassengerCameraOffset x="0.000000" y="0.000000" z="0.000000" />
      <vfxInfoName>{{VFX}}</vfxInfoName>
      <shouldUseCinematicViewMode value="true" />
      <shouldCameraTransitionOnClimbUpDown value="false" />
      <shouldCameraIgnoreExiting value="false" />
      <AllowPretendOccupants value="{{ALLOWPRETEND}}" />
      <AllowJoyriding value="true" />
      <AllowSundayDriving value="true" />
      <AllowBodyColorMapping value="true" />
      <wheelScale value="{{WHEELSCALE}}" />
      <wheelScaleRear value="{{WHEELSCALE}}" />
      <dirtLevelMin value="0.000000" />
      <dirtLevelMax value="0.300000" />
      <envEffScaleMin value="0.000000" />
      <envEffScaleMax value="1.000000" />
      <envEffScaleMin2 value="0.000000" />
      <envEffScaleMax2 value="1.000000" />
      <damageMapScale value="0.600000" />
      <damageOffsetScale value="1.000000" />
      <diffuseTint value="0x00FFFFFF" />
      <steerWheelMult value="{{STEERWHEELMULT}}" />
      <HDTextureDist value="5.000000" />
      <lodDistances content="float_array">
        15.000000
        30.000000
        50.000000
        100.000000
        500.000000
        500.000000
      </lodDistances>
      <minSeatHeight value="{{MINSEATHEIGHT}}" />
      <identicalModelSpawnDistance value="20" />
      <maxNumOfSameColor value="10" />
      <defaultBodyHealth value="1000.000000" />
      <pretendOccupantsScale value="1.000000" />
      <visibleSpawnDistScale value="1.000000" />
      <trackerPathWidth value="2.000000" />
      <weaponForceMult value="1.000000" />
      <frequency value="50" />
      <swankness>SWANKNESS_5</swankness>
      <maxNum value="5" />
      <flags>{{FLAGS}}</flags>
      <type>{{TYPE}}</type>
      <plateType>{{PLATE}}</plateType>
      <dashboardType>{{DASHBOARD}}</dashboardType>
      <vehicleClass>{{CLASS}}</vehicleClass>
      <wheelType>{{WHEEL}}</wheelType>
      <trailers />
      <additionalTrailers />
      <drivers />
      <extraIncludes />
      <doorsWithCollisionWhenClosed />
      <driveableDoors />
      <bumpersNeedToCollideWithMap value="false" />
      <needsRopeTexture value="false" />
      <requiredExtras />
      <rewards />
      <cinematicPartCamera>
{{CINEMATICPARTS}}
      </cinematicPartCamera>
      {{NMBRACE}}
      <buoyancySphereOffset x="0.000000" y="0.000000" z="0.000000" />
      <buoyancySphereSizeScale value="1.000000" />
      {{FIRSTPERSONDRIVEBY}}
    </Item>
""";

    private const string CarVariationsTemplate = """
<?xml version="1.0" encoding="UTF-8"?>
<CVehicleModelInfoVariation>
  <variationData>
{{ITEMS}}
  </variationData>
</CVehicleModelInfoVariation>
""";

    private const string CarVariationItemTemplate = """
    <Item>
      <modelName>{{MODEL}}</modelName>
      <colors>
        <Item>
          <indices content="char_array">
            0
            0
            0
            156
          </indices>
          <liveries>
            <Item value="false" />
            <Item value="false" />
            <Item value="false" />
            <Item value="false" />
            <Item value="false" />
            <Item value="false" />
            <Item value="false" />
            <Item value="false" />
          </liveries>
        </Item>
      </colors>
{{KITS}}
      <windowsWithExposedEdges />
      <plateProbabilities>
        <Probabilities>
          <Item>
            <Name>Standard White</Name>
            <Value value="100" />
          </Item>
        </Probabilities>
      </plateProbabilities>
      <lightSettings value="0" />
      <sirenSettings value="0" />
    </Item>
""";

    private const string HandlingTemplate = """
<?xml version="1.0" encoding="UTF-8"?>
<CHandlingDataMgr>
  <HandlingData>
{{ITEMS}}
  </HandlingData>
</CHandlingDataMgr>
""";

    private const string CarHandlingItemTemplate = """
    <Item type="CHandlingData">
      <handlingName>{{HANDLING}}</handlingName>
      <fMass value="1500.000000" />
      <fInitialDragCoeff value="9.000000" />
      <fPercentSubmerged value="85.000000" />
      <vecCentreOfMassOffset x="0.000000" y="-0.050000" z="0.400000" />
      <vecInertiaMultiplier x="1.200000" y="1.500000" z="1.000000" />
      <fDriveBiasFront value="0.000000" />
      <nInitialDriveGears value="6" />
      <fInitialDriveForce value="0.300000" />
      <fDriveInertia value="1.000000" />
      <fClutchChangeRateScaleUpShift value="2.500000" />
      <fClutchChangeRateScaleDownShift value="2.500000" />
      <fInitialDriveMaxFlatVel value="140.000000" />
      <fBrakeForce value="0.900000" />
      <fBrakeBiasFront value="0.450000" />
      <fHandBrakeForce value="0.700000" />
      <fSteeringLock value="28.000000" />
      <fTractionCurveMax value="2.200000" />
      <fTractionCurveMin value="2.000000" />
      <fTractionCurveLateral value="22.500000" />
      <fTractionSpringDeltaMax value="0.050000" />
      <fLowSpeedTractionLossMult value="1.000000" />
      <fCamberStiffnesss value="0.000000" />
      <fTractionBiasFront value="0.480000" />
      <fTractionLossMult value="1.000000" />
      <fSuspensionForce value="2.000000" />
      <fSuspensionCompDamp value="1.200000" />
      <fSuspensionReboundDamp value="2.600000" />
      <fSuspensionUpperLimit value="0.080000" />
      <fSuspensionLowerLimit value="-0.100000" />
      <fSuspensionRaise value="0.000000" />
      <fSuspensionBiasFront value="0.500000" />
      <fAntiRollBarForce value="0.600000" />
      <fAntiRollBarBiasFront value="0.500000" />
      <fRollCentreHeightFront value="0.300000" />
      <fRollCentreHeightRear value="0.300000" />
      <fCollisionDamageMult value="0.700000" />
      <fWeaponDamageMult value="1.000000" />
      <fDeformationDamageMult value="0.700000" />
      <fEngineDamageMult value="1.500000" />
      <fPetrolTankVolume value="65.000000" />
      <fOilVolume value="5.000000" />
      <fSeatOffsetDistX value="0.000000" />
      <fSeatOffsetDistY value="0.000000" />
      <fSeatOffsetDistZ value="0.000000" />
      <nMonetaryValue value="35000" />
      <strModelFlags>440010</strModelFlags>
      <strHandlingFlags>0</strHandlingFlags>
      <strDamageFlags>20</strDamageFlags>
      <AIHandling>AVERAGE</AIHandling>
      <SubHandlingData>
        <Item type="CCarHandlingData">
          <fBackEndPopUpCarImpulseMult value="0.075000" />
          <fBackEndPopUpBuildingImpulseMult value="0.030000" />
          <fBackEndPopUpMaxDeltaSpeed value="0.250000" />
        </Item>
        <Item type="NULL" />
        <Item type="NULL" />
      </SubHandlingData>
    </Item>
""";

    private const string BikeHandlingItemTemplate = """
    <Item type="CHandlingData">
      <handlingName>{{HANDLING}}</handlingName>
      <fMass value="230.000000" />
      <fInitialDragCoeff value="5.100000" />
      <fPercentSubmerged value="95.000000" />
      <vecCentreOfMassOffset x="0.000000" y="-0.020000" z="-0.120000" />
      <vecInertiaMultiplier x="1.050000" y="1.050000" z="1.150000" />
      <fDriveBiasFront value="0.000000" />
      <nInitialDriveGears value="6" />
      <fInitialDriveForce value="0.355000" />
      <fDriveInertia value="1.120000" />
      <fClutchChangeRateScaleUpShift value="2.600000" />
      <fClutchChangeRateScaleDownShift value="2.400000" />
      <fInitialDriveMaxFlatVel value="70.000000" />
      <fBrakeForce value="1.250000" />
      <fBrakeBiasFront value="0.620000" />
      <fHandBrakeForce value="1.450000" />
      <fSteeringLock value="43.000000" />
      <fTractionCurveMax value="2.520000" />
      <fTractionCurveMin value="2.420000" />
      <fTractionCurveLateral value="23.200000" />
      <fTractionSpringDeltaMax value="0.065000" />
      <fLowSpeedTractionLossMult value="0.900000" />
      <fCamberStiffnesss value="1.100000" />
      <fTractionBiasFront value="0.460000" />
      <fTractionLossMult value="0.900000" />
      <fSuspensionForce value="7.900000" />
      <fSuspensionCompDamp value="2.700000" />
      <fSuspensionReboundDamp value="5.300000" />
      <fSuspensionUpperLimit value="0.200000" />
      <fSuspensionLowerLimit value="-0.160000" />
      <fSuspensionRaise value="-0.005000" />
      <fSuspensionBiasFront value="0.490000" />
      <fAntiRollBarForce value="0.250000" />
      <fAntiRollBarBiasFront value="0.500000" />
      <fRollCentreHeightFront value="0.200000" />
      <fRollCentreHeightRear value="0.200000" />
      <fCollisionDamageMult value="1.000000" />
      <fWeaponDamageMult value="1.000000" />
      <fDeformationDamageMult value="0.800000" />
      <fEngineDamageMult value="1.500000" />
      <fPetrolTankVolume value="65.000000" />
      <fOilVolume value="5.000000" />
      <fSeatOffsetDistX value="0.000000" />
      <fSeatOffsetDistY value="0.000000" />
      <fSeatOffsetDistZ value="0.000000" />
      <nMonetaryValue value="20000" />
      <strModelFlags>440010</strModelFlags>
      <strHandlingFlags>1</strHandlingFlags>
      <strDamageFlags>20</strDamageFlags>
      <AIHandling>AVERAGE</AIHandling>
      <SubHandlingData>
        <Item type="CBikeHandlingData">
          <fLeanFwdCOMMult value="0.000000" />
          <fLeanFwdForceMult value="12.500000" />
          <fLeanBakCOMMult value="0.000000" />
          <fLeanBakForceMult value="13.200000" />
          <fMaxBankAngle value="40.000000" />
          <fFullAnimAngle value="40.000000" />
          <fDesLeanReturnFrac value="0.140000" />
          <fStickLeanMult value="1.000000" />
          <fBrakingStabilityMult value="-0.600000" />
          <fInAirSteerMult value="-2.200000" />
          <fWheelieBalancePoint value="10.000000" />
          <fStoppieBalancePoint value="-10.000000" />
          <fWheelieSteerMult value="-0.450000" />
          <fRearBalanceMult value="60.000000" />
          <fFrontBalanceMult value="85.000000" />
          <fBikeGroundSideFrictionMult value="1.350000" />
          <fBikeWheelGroundSideFrictionMult value="1.100000" />
          <fBikeOnStandLeanAngle value="-10.850000" />
          <fBikeOnStandSteerAngle value="0.300000" />
          <fJumpForce value="0.000000" />
        </Item>
        <Item type="NULL" />
        <Item type="NULL" />
      </SubHandlingData>
    </Item>
""";

    private const string DirtBikeHandlingItemTemplate = """
    <Item type="CHandlingData">
      <handlingName>{{HANDLING}}</handlingName>
      <fMass value="200.000000" />
      <fInitialDragCoeff value="5.200000" />
      <fPercentSubmerged value="95.000000" />
      <vecCentreOfMassOffset x="0.000000" y="-0.060000" z="-0.125000" />
      <vecInertiaMultiplier x="1.050000" y="1.050000" z="1.180000" />
      <fDriveBiasFront value="0.000000" />
      <nInitialDriveGears value="5" />
      <fInitialDriveForce value="0.500000" />
      <fDriveInertia value="1.200000" />
      <fClutchChangeRateScaleUpShift value="3.400000" />
      <fClutchChangeRateScaleDownShift value="3.100000" />
      <fInitialDriveMaxFlatVel value="70.000000" />
      <fBrakeForce value="1.280000" />
      <fBrakeBiasFront value="0.610000" />
      <fHandBrakeForce value="1.350000" />
      <fSteeringLock value="40.000000" />
      <fTractionCurveMax value="2.520000" />
      <fTractionCurveMin value="2.420000" />
      <fTractionCurveLateral value="23.200000" />
      <fTractionSpringDeltaMax value="0.065000" />
      <fLowSpeedTractionLossMult value="0.900000" />
      <fCamberStiffnesss value="1.050000" />
      <fTractionBiasFront value="0.450000" />
      <fTractionLossMult value="0.900000" />
      <fSuspensionForce value="7.300000" />
      <fSuspensionCompDamp value="2.200000" />
      <fSuspensionReboundDamp value="4.300000" />
      <fSuspensionUpperLimit value="0.200000" />
      <fSuspensionLowerLimit value="-0.220000" />
      <fSuspensionRaise value="-0.005000" />
      <fSuspensionBiasFront value="0.500000" />
      <fAntiRollBarForce value="0.250000" />
      <fAntiRollBarBiasFront value="0.500000" />
      <fRollCentreHeightFront value="0.160000" />
      <fRollCentreHeightRear value="0.160000" />
      <fCollisionDamageMult value="1.000000" />
      <fWeaponDamageMult value="0.900000" />
      <fDeformationDamageMult value="0.700000" />
      <fEngineDamageMult value="1.200000" />
      <fPetrolTankVolume value="65.000000" />
      <fOilVolume value="5.000000" />
      <fSeatOffsetDistX value="0.000000" />
      <fSeatOffsetDistY value="0.000000" />
      <fSeatOffsetDistZ value="0.000000" />
      <nMonetaryValue value="12000" />
      <strModelFlags>440010</strModelFlags>
      <strHandlingFlags>20001</strHandlingFlags>
      <strDamageFlags>20</strDamageFlags>
      <AIHandling>AVERAGE</AIHandling>
      <SubHandlingData>
        <Item type="CBikeHandlingData">
          <fLeanFwdCOMMult value="0.000000" />
          <fLeanFwdForceMult value="12.300000" />
          <fLeanBakCOMMult value="0.000000" />
          <fLeanBakForceMult value="13.700000" />
          <fMaxBankAngle value="41.000000" />
          <fFullAnimAngle value="40.000000" />
          <fDesLeanReturnFrac value="0.110000" />
          <fStickLeanMult value="1.000000" />
          <fBrakingStabilityMult value="-0.900000" />
          <fInAirSteerMult value="-2.200000" />
          <fWheelieBalancePoint value="10.000000" />
          <fStoppieBalancePoint value="-10.000000" />
          <fWheelieSteerMult value="-0.450000" />
          <fRearBalanceMult value="60.000000" />
          <fFrontBalanceMult value="85.000000" />
          <fBikeGroundSideFrictionMult value="1.350000" />
          <fBikeWheelGroundSideFrictionMult value="1.100000" />
          <fBikeOnStandLeanAngle value="-15.000000" />
          <fBikeOnStandSteerAngle value="0.300000" />
          <fJumpForce value="0.000000" />
        </Item>
        <Item type="NULL" />
        <Item type="NULL" />
      </SubHandlingData>
    </Item>
""";

    private const string PoliceBikeHandlingItemTemplate = """
    <Item type="CHandlingData">
      <handlingName>{{HANDLING}}</handlingName>
      <fMass value="230.000000" />
      <fInitialDragCoeff value="5.000000" />
      <fPercentSubmerged value="95.000000" />
      <vecCentreOfMassOffset x="0.000000" y="-0.020000" z="-0.125000" />
      <vecInertiaMultiplier x="1.050000" y="1.050000" z="1.150000" />
      <fDriveBiasFront value="0.000000" />
      <nInitialDriveGears value="6" />
      <fInitialDriveForce value="0.420000" />
      <fDriveInertia value="1.150000" />
      <fClutchChangeRateScaleUpShift value="2.900000" />
      <fClutchChangeRateScaleDownShift value="2.600000" />
      <fInitialDriveMaxFlatVel value="70.000000" />
      <fBrakeForce value="1.300000" />
      <fBrakeBiasFront value="0.620000" />
      <fHandBrakeForce value="1.450000" />
      <fSteeringLock value="42.000000" />
      <fTractionCurveMax value="2.560000" />
      <fTractionCurveMin value="2.460000" />
      <fTractionCurveLateral value="23.400000" />
      <fTractionSpringDeltaMax value="0.065000" />
      <fLowSpeedTractionLossMult value="0.900000" />
      <fCamberStiffnesss value="1.100000" />
      <fTractionBiasFront value="0.460000" />
      <fTractionLossMult value="0.900000" />
      <fSuspensionForce value="8.200000" />
      <fSuspensionCompDamp value="2.850000" />
      <fSuspensionReboundDamp value="5.450000" />
      <fSuspensionUpperLimit value="0.200000" />
      <fSuspensionLowerLimit value="-0.160000" />
      <fSuspensionRaise value="-0.005000" />
      <fSuspensionBiasFront value="0.490000" />
      <fAntiRollBarForce value="0.300000" />
      <fAntiRollBarBiasFront value="0.500000" />
      <fRollCentreHeightFront value="0.200000" />
      <fRollCentreHeightRear value="0.200000" />
      <fCollisionDamageMult value="1.000000" />
      <fWeaponDamageMult value="1.000000" />
      <fDeformationDamageMult value="0.800000" />
      <fEngineDamageMult value="1.500000" />
      <fPetrolTankVolume value="65.000000" />
      <fOilVolume value="5.000000" />
      <fSeatOffsetDistX value="0.000000" />
      <fSeatOffsetDistY value="0.000000" />
      <fSeatOffsetDistZ value="0.000000" />
      <nMonetaryValue value="20000" />
      <strModelFlags>440010</strModelFlags>
      <strHandlingFlags>1</strHandlingFlags>
      <strDamageFlags>20</strDamageFlags>
      <AIHandling>AVERAGE</AIHandling>
      <SubHandlingData>
        <Item type="CBikeHandlingData">
          <fLeanFwdCOMMult value="0.000000" />
          <fLeanFwdForceMult value="12.700000" />
          <fLeanBakCOMMult value="0.000000" />
          <fLeanBakForceMult value="13.400000" />
          <fMaxBankAngle value="40.000000" />
          <fFullAnimAngle value="40.000000" />
          <fDesLeanReturnFrac value="0.130000" />
          <fStickLeanMult value="1.000000" />
          <fBrakingStabilityMult value="-0.700000" />
          <fInAirSteerMult value="-2.200000" />
          <fWheelieBalancePoint value="10.000000" />
          <fStoppieBalancePoint value="-10.000000" />
          <fWheelieSteerMult value="-0.450000" />
          <fRearBalanceMult value="60.000000" />
          <fFrontBalanceMult value="85.000000" />
          <fBikeGroundSideFrictionMult value="1.350000" />
          <fBikeWheelGroundSideFrictionMult value="1.100000" />
          <fBikeOnStandLeanAngle value="-10.850000" />
          <fBikeOnStandSteerAngle value="0.300000" />
          <fJumpForce value="0.000000" />
        </Item>
        <Item type="NULL" />
        <Item type="NULL" />
      </SubHandlingData>
    </Item>
""";
}
