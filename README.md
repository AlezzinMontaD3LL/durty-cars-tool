<div align="center">
  <img src="docs/banner.svg" alt="Durty Cars Tool" width="100%">
</div>

# Durty Cars Tool

**Constructor de recursos vehiculares para FiveM: arrastra tus coches, revisa los datos y genera el pack listo para el servidor.**

[![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![WPF](https://img.shields.io/badge/UI-WPF-0C54C2)](#)
[![Windows](https://img.shields.io/badge/Windows-10%2F11-0078D6?logo=windows&logoColor=white)](#)
[![Licencia](https://img.shields.io/badge/Licencia-MIT-22C55E)](LICENSE)

---

## Vista rápida

![Interfaz principal](docs/ui-final.png)

---

## Qué hace

- **Arrastra y suelta** archivos `.yft`, `.ytd`, `.ydr`, `.ybn`, `.ydd`, `.meta`, `.awc`, `.dat` y `.rel`, o una carpeta completa.
- Agrupa automáticamente los archivos por vehículo y detecta modelos, texturas, mods y archivos extra.
- Reconoce **coches y motos** (tipo, layout, audio, cámara y handling `CCarHandlingData` / `CBikeHandlingData`).
- Editor por vehículo: **código spawn**, nombre visible, marca, clase, tipo, audio y layout.
- **Valida** spawns duplicados, modelos ausentes, archivos repetidos y cambios de nombre.
- **Genera los metas que falten**: `vehicles.meta`, `carvariations.meta` y `handling.meta`.
- **Respeta tus metas**: si el mod trae `carcols.meta`, `vehiclelayouts.meta`, `vehicles.meta` o cualquier otro `.meta`, se copia tal cual en `data/`. Si hay `vehicles.meta` o `carvariations.meta` propios, bloquea el renombrado automático para no romper referencias.
- Copia los archivos a `stream/` y los renombra si cambias el spawn.
- Crea `fxmanifest.lua` con autor, descripción, archivos y `data_file`, además de `vehicle_names.lua` y un `README.md` del recurso.
- Incluye audio (`audio/` y `data_file`) cuando el pack lo necesita.
- Guarda y abre proyectos `.durtycars` para seguir trabajando otro día.
- Exporta la carpeta del recurso y, si quieres, un **ZIP** listo para subir.

---

## Capturas

![Pack construido](docs/ui-built.png)

---

## Descarga

- **Listo para usar:** descarga `DurtyCarsTool-v1.0.0-win-x64.zip` desde [Releases](https://github.com/AlezzinMontaD3LL/durty-cars-tool/releases/latest), descomprime y ejecuta `DurtyCarsTool.exe`. Es autocontenido: no necesitas instalar .NET.
- **Desde el código:** clona el repositorio y compílalo (ver [Instalación y compilación](#instalación-y-compilación)).

---

## Requisitos

Para **usar** la herramienta:

- Windows 10 u 11 (x64).
- El ejecutable publicado (no requiere .NET instalado).

Para **compilar** desde el código:

- [.NET 9 SDK](https://dotnet.microsoft.com/download).
- Visual Studio 2022+ opcional (el proyecto es WPF).

---

## Instalación y compilación

```powershell
git clone https://github.com/AlezzinMontaD3LL/durty-cars-tool.git
cd durty-cars-tool

# Compilar y ejecutar en desarrollo
dotnet build DurtyCarsTool.sln -c Release
dotnet run --project src/DurtyCarsTool.App

# Compilar, probar, publicar el ejecutable y crear el ZIP
.\build.ps1
```

`.\build.ps1` deja el ejecutable en `dist\Durty Cars Tool\DurtyCarsTool.exe` y el ZIP en `dist\DurtyCarsTool-v1.0.0-win-x64.zip`.

### Generar un ejecutable manualmente

```powershell
dotnet publish src/DurtyCarsTool.App/DurtyCarsTool.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o "dist/Durty Cars Tool"
```

El resultado queda en `dist/Durty Cars Tool/`. Usa `--self-contained false` si prefieres un ejecutable ligero que dependa del .NET 9 Desktop Runtime.

### Pruebas

```powershell
dotnet run --project tests/DurtyCarsTool.Tests -c Release
```

El proyecto de pruebas incluye comprobaciones de escaneo, agrupación, generación de metas, motos, renombrado, bloqueo de metas propios, proyectos `.durtycars` y construcción de recursos con ZIP.

---

## Uso

1. Abre **Durty Cars Tool**.
2. Arrastra los archivos del vehículo o la carpeta del mod a la ventana.
3. Revisa la lista de vehículos detectados.
4. Selecciona cada vehículo y ajusta sus datos.
5. Escribe el **nombre del recurso** (sin espacios) y el autor.
6. Elige la carpeta de salida y las opciones de construcción.
7. Pulsa **CONSTRUIR** (o `F5`).

### Atajos

| Atajo | Acción |
|---|---|
| `Ctrl+N` | Nuevo proyecto |
| `Ctrl+O` | Abrir proyecto `.durtycars` |
| `Ctrl+S` | Guardar proyecto |
| `F5` | Construir recurso |
| `Esc` | Cancelar una construcción en curso |

### Estructura generada

```text
mi_pack/
├─ fxmanifest.lua
├─ vehicle_names.lua      # nombres visibles (si la opción está activada)
├─ README.md
├─ data/
│  ├─ vehicles.meta
│  ├─ carvariations.meta
│  ├─ handling.meta
│  └─ ...                 # metas propios del mod, copiados tal cual
├─ stream/
│  ├─ adder.yft
│  ├─ adder_hi.yft
│  ├─ adder.ytd
│  └─ ...
└─ audio/                 # solo si el pack incluye audio
```

> Los metas que ya traiga tu mod se respetan: la herramienta solo genera los que faltan y avisa cuando detecta datos que debes revisar a mano. El handling generado sirve para coches y motos; para barcos, aviones o vehículos especiales conviene incluir el `handling.meta` original.

---

## Estructura del repositorio

```text
durty-cars-tool/
├─ DurtyCarsTool.sln
├─ build.ps1                   # Compila, prueba, publica y empaqueta
├─ src/
│  ├─ DurtyCarsTool.App/      # Interfaz WPF, vista y servicios de la app
│  └─ DurtyCarsTool.Core/     # Escaneo, agrupación, metas y construcción
├─ tests/
│  └─ DurtyCarsTool.Tests/    # Pruebas de consola
├─ tools/
│  └─ generate_assets.py      # Generación del logo e icono
└─ docs/
   ├─ banner.svg
   ├─ ui-final.png
   └─ ui-built.png
```

---

## Aviso legal

Este proyecto no incluye vehículos, modelos, texturas ni ningún recurso con derechos de autor de GTA V o FiveM. Trabaja únicamente con contenido que tengas permiso de usar y distribuir.

*Grand Theft Auto V* y *FiveM* son marcas de sus respectivos propietarios. Este proyecto no está afiliado a Rockstar Games, Take-Two Interactive ni Cfx.re.

---

## Licencia

Distribuido bajo licencia **MIT**. Consulta [LICENSE](LICENSE).

<div align="center">

**© 2026 AlezzinMontana.DLL**

Hecho por [AlezzinMontana.DLL](https://github.com/AlezzinMontaD3LL)

</div>
