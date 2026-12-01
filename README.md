# CleanStats

Aplicación de escritorio WPF para Windows 11 destinada a analizar el uso del almacenamiento, identificar archivos candidatos a basura y permitir limpiarlos con confirmación.

El proyecto clasifica archivos temporales, caché, registros, volcados y otros elementos que podrían requerir revisión.

**Principio de seguridad:** el escaneo no modifica archivos. La limpieza es **opcional**, requiere selección y confirmación explícitas, y envía los archivos a la **Papelera de reciclaje** (no borrado permanente).

## Requisitos de desarrollo

- Windows 11 x64.
- .NET 10 SDK.
- Visual Studio compatible con .NET 10 y la carga de trabajo **Desarrollo de escritorio de .NET**, o CLI de .NET 10.

## Estructura de la solución

- `src/CleanStats.App`: interfaz WPF, composición de dependencias y visualización de resultados.
- `src/CleanStats.Core`: modelos de dominio, contratos y lógica de clasificación.
- `src/CleanStats.Infrastructure`: implementaciones para el acceso al sistema de archivos, escaneo y limpieza a la Papelera.
- `tests/CleanStats.Core.Tests`: pruebas automatizadas de dominio.
- `tests/CleanStats.Infrastructure.Tests`: pruebas automatizadas de infraestructura.

## Funcionalidades implementadas

- Escaneo de directorios y archivos.
- Exclusión de rutas configuradas.
- Opción para incluir archivos ocultos.
- Obtención de metadatos de archivos.
- Clasificación por categorías:
  - Temporary
  - Cache
  - Log
  - Dump
  - Other
- Identificación de archivos que requieren revisión manual.
- Seguimiento del progreso del escaneo.
- Registro de incidencias durante el análisis.
- Cancelación del escaneo.
- Resumen de resultados y estadísticas de almacenamiento.
- Visualización gráfica de resultados.
- Selección múltiple y limpieza confirmada hacia la Papelera (auto-marca Temporary/Cache/Log/Dump clasificados; el usuario puede marcar cualquier fila).
- Indicadores de espacio libre en disco y estimación tras la limpieza según la selección.

## Arquitectura

La solución está organizada en tres proyectos principales:

- **App:** presentación e interacción con el usuario.
- **Core:** dominio y contratos, independiente de la interfaz y de la infraestructura.
- **Infrastructure:** implementaciones concretas de los contratos definidos en Core.

Las dependencias están organizadas para mantener el dominio independiente de los detalles de infraestructura y presentación.

## Compilar y ejecutar pruebas

Desde la raíz de la solución:

```powershell
dotnet restore .\CleanStats.sln
dotnet build .\CleanStats.sln --configuration Debug
dotnet test .\CleanStats.sln --configuration Debug
```

## Estado del proyecto

El proyecto se encuentra en desarrollo.

La funcionalidad de escaneo, clasificación y limpieza a la Papelera está implementada y cuenta con pruebas automatizadas.

## Alcance y seguridad

CleanStats analiza y puede limpiar candidatos a basura **solo con confirmación del usuario**.

- El escaneo no elimina ni modifica archivos.
- La limpieza envía a la Papelera de reciclaje (recuperable desde el Explorador de Windows).
- No hay borrado permanente ni limpieza automática en esta etapa.
- Tras el escaneo se auto-seleccionan Temporal/Cache/Log/Dump clasificados; el resto se puede marcar a mano y limpiar con confirmación.
