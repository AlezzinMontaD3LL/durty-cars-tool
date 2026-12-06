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
- Editor por vehículo: **código spawn**, nombre visible, marca, clase, tipo, audio y layout.
- **Valida** spawns duplicados, modelos ausentes, archivos repetidos y cambios de nombre.
- **Genera los metas que falten**: `vehicles.meta`, `carvariations.meta`, `carcols.meta`, `handling.meta` y `vehiclelayouts.meta`.
- Copia los archivos a `stream/` y los renombra si cambias el spawn.
- Crea el `fxmanifest.lua` con autor, descripción, archivos y data files.
- Incluye audio (`audio/` y `data_file`) cuando el pack lo necesita.
- Guarda y abre proyectos `.durtycars` para seguir trabajando otro día.
- Exporta la carpeta del recurso y, si quieres, un **ZIP** listo para subir.

---

## Capturas

![Pack construido](docs/ui-built.png)

---

## Requisitos

Para **usar** la herramienta:

- Windows 10 u 11.
- El ejecutable publicado, o el **.NET 9 Desktop Runtime**.

Para **compilar** desde el código:

- [.NET 9 SDK](https://dotnet.microsoft.com/download).
- Visual Studio 2022+ opcional (el proyecto es WPF).

---

## Instalación y compilación

```bash
git clone https://github.com/DevAlezzinMontana/durty-cars-tool.git
cd durty-cars-tool

# Compilar
dotnet build DurtyCarsTool.sln -c Release

# Ejecutar
dotnet run --project src/DurtyCarsTool.App
```

### Generar un ejecutable

```bash
dotnet publish src/DurtyCarsTool.App/DurtyCarsTool.App.csproj ^
  -c Release -r win-x64 --self-contained false ^
  -p:PublishSingleFile=true
```

El resultado queda en `src/DurtyCarsTool.App/bin/Release/net9.0-windows/win-x64/publish/`.

### Pruebas

```bash
dotnet run --project tests/DurtyCarsTool.Tests -c Release
```

El proyecto de pruebas incluye comprobaciones de escaneo, agrupación, generación de metas y construcción de recursos.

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
├─ vehicles.meta
├─ carvariations.meta
├─ carcols.meta
├─ handling.meta
├─ vehiclelayouts.meta
├─ stream/
│  ├─ adder.yft
│  ├─ adder_hi.yft
│  ├─ adder.ytd
│  └─ ...
└─ audio/            # solo si el pack incluye audio
```

> Los metas que ya traiga tu mod se respetan. La herramienta solo genera los que faltan y avisa cuando detecta datos que debes revisar a mano.

---

## Estructura del repositorio

```text
durty-cars-tool/
├─ DurtyCarsTool.sln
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

Hecho por [AlezzinMontana.DLL](https://github.com/DevAlezzinMontana)

</div>
