# CleanStats

Aplicación de escritorio WPF para Windows 11 destinada a analizar el uso del almacenamiento, identificar archivos y clasificarlos según criterios de limpieza.

El proyecto tiene como objetivo proporcionar información sobre archivos temporales, caché, registros, volcados y otros archivos que podrían requerir revisión.

**Principio de seguridad:** CleanStats opera en modo de solo lectura. No elimina, modifica ni mueve archivos.

## Requisitos de desarrollo

- Windows 11 x64.
- .NET 10 SDK.
- Visual Studio compatible con .NET 10 y la carga de trabajo **Desarrollo de escritorio de .NET**, o CLI de .NET 10.

## Estructura de la solución

- `src/CleanStats.App`: interfaz WPF, composición de dependencias y visualización de resultados.
- `src/CleanStats.Core`: modelos de dominio, contratos y lógica de clasificación.
- `src/CleanStats.Infrastructure`: implementaciones para el acceso al sistema de archivos y ejecución del escaneo.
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

La funcionalidad de escaneo y clasificación está implementada y cuenta con pruebas automatizadas.

La validación del comportamiento del escáner y las siguientes mejoras de arquitectura y experiencia de usuario continúan en desarrollo.

## Alcance y seguridad

CleanStats es una herramienta de análisis, no de limpieza automática.

Actualmente:

- No elimina archivos.
- No modifica el contenido de los archivos.
- No mueve archivos.
- No realiza operaciones destructivas sobre el sistema de archivos.

Cualquier funcionalidad futura que implique modificaciones o eliminación de archivos deberá evaluarse y aprobarse como una etapa independiente.
