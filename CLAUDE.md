# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Proyecto

Arkon-ONE: ERP de escritorio/móvil para una empresa colombiana de bordado. Aplicación **.NET MAUI Blazor Hybrid** con SQLite embebido. UI en español.

## Build / Run

```bash
# Build (Windows)
dotnet build Arkon-ONE/GUI.csproj
```

**Ejecutar SIEMPRE desde Visual Studio con F5 (perfil "Windows Machine", MsixPackage)**. La app corre empaquetada (MSIX): su SQLite vive en `%LOCALAPPDATA%\Packages\com.companyname.arkonone_*\LocalState\arkon_one.db`. `dotnet run` desde CLI lanza el exe SIN identidad de paquete → `FileSystem.AppDataDirectory` apunta a otra carpeta → verías una DB vacía. No "perdiste" datos: es otra ruta.

Solución: `Arkon-ONE.slnx` (formato slnx, no sln). Visual Studio 2022 17.14+ requerido.

**Target frameworks**: el GUI declara SOLO `net10.0-windows10.0.19041.0` (decisión 2026-09-14: el restore multi-TFM rompía VS/CLI sin workloads móviles). La lista completa para volver a Android/iOS está en el comentario de `GUI.csproj` — al re-habilitarla se reinstalan los gotchas de restore/NU1012 que estaban documentados aquí.

No hay test project. No hay linter configurado.

## Arquitectura

Cuatro proyectos en capas clásicas:

- **Entidades/** — POCOs de EF Core. Modela dominio colombiano: `Paises`, `Departamentos`, `Ciudades`, `ZonasHorarias`, `Direcciones` normalizadas; clientes/proveedores con direcciones múltiples; `OrdenesTrabajo` + `ItemsOrdenTrabajo` (ventas/bordados); `OrdenesCompra` + `ItemsOrdenCompra` + `RecepcionesCompra`; `Productos` con `VariantesProductos` y `ExistenciasInventario` por `Ubicaciones`; `MovimientosInventario` para trazabilidad; `ConfiguracionEmpresa` (IVA, datos fiscales).
- **AccesoDatos/** — `SistemaGestionContext` (DbContext SQLite, fluent config + seed en `OnModelCreating`). `Migrations/` contiene las migraciones EF (se aplican con `Database.Migrate()` en `MauiProgram.cs` al arrancar).
- **LogicaNegocio/** — Servicios inyectados como **Transient** (ver `MauiProgram.cs`), todos usan `IDbContextFactory<SistemaGestionContext>` y crean un contexto por operación (`await using var context = await _contextFactory.CreateDbContextAsync();`). `GlobalState` es **Singleton** y guarda `UsuarioActual` para sesión. DTOs en `DTOs/`, contratos en `Interfaces/`.
- **Arkon-ONE/** — Host MAUI. `MauiProgram.cs` registra EF (`AddDbContextFactory`) + servicios y ejecuta `db.Database.Migrate()` al inicio. `MainPage.xaml` monta `BlazorWebView`. Rutas Blazor en `Components/Pages/`: `Home`, `Ventas`, `Pedidos`, `Cotizaciones`, `Clientes`, `Inventario`, `Caja`, `Metricas`, `Configuracion`, `Compras`, `AnalisisProductos`, `Auth/`. Layout en `Components/Layout/` (MainLayout con `ErrorBoundary` alrededor de `@Body`, NavMenu, Header_, BottomNavMovil, AuthGuard). UI usa **Radzen.Blazor** + modales con divs `.overlay`. CSS global en `wwwroot/app.css` + Bootstrap.

## Patrones y gotchas

- **DbContext y concurrencia (CRÍTICO)**: todos los servicios y páginas deben usar `IDbContextFactory` y crear un contexto por operación. NUNCA inyectar `SistemaGestionContext` plano en un servicio o componente Blazor: Blazor Hybrid resuelve desde el root scope, así que un scoped DbContext = instancia compartida por toda la app → `InvalidOperationException: A second operation was started on this context instance` → muere el renderer → menú y página congelados. Por la misma razón, NO paralelizar queries con `Task.WhenAll` sobre servicios (usar awaits secuenciales). `MainLayout` tiene un `ErrorBoundary` alrededor de `@Body` que convierte excepciones de render en pantalla de error con botón Reintentar — mantenerlo.
- **Event handlers**: nunca `async void` sin try/catch (las excepciones en `async void` matan el proceso, el `ErrorBoundary` no las captura). Los handlers `LocationChanged` y `System.Timers.Timer.Elapsed` son `void` por firma → envolver cuerpo en try/catch. No usar fire-and-forget (`_ = Task`) para código que toca DB o llama `StateHasChanged` — si es necesario, await.
- **DB schema changes**: usar migraciones EF (`dotnet ef migrations add <Nombre> --project AccesoDatos/AccesoDatos.csproj --startup-project AccesoDatos/AccesoDatos.csproj`). `MauiProgram.cs` ejecuta `Migrate()` al arrancar (con bootstrap de `__EFMigrationsHistory` para DBs legacy creadas con `EnsureCreated`). No re-agregar `EnsureCreated()` — ya se eliminó de `App.xaml.cs` por ser estrategia duplicada.
- **Auth**: `GlobalState.UsuarioActual` (Singleton). Las páginas verifican sesión inyectando `GlobalState`. No hay tokens ni ASP.NET Identity. Permisos por sección vía `AutorizacionService` + `AuthGuard.razor`.
- **Moneda/IVA**: leídos desde `ConfiguracionEmpresa` vía `EmpresaService`. No hardcodear `0.19m` — consultar la entidad.
- **Ventanas/Modales**: mezcla de componentes **Radzen.Blazor** (botones, inputs, grids, dropdowns) + modales con divs `.overlay` + `.modal` en Blazor. Confirmaciones centralizadas usar `ConfirmModal.razor`/`ValidacionModal.razor` cuando sea posible.
- **Razor + inline styles**: muchas páginas tienen bloques `<style>` inline y `style="..."` atributo por atributo. Cuidado con duplicar el atributo `style` en un mismo elemento (causa error de compilación `RZ10007`).
- **Target framework**: los 4 proyectos son `net10.0`. EF Core `8.0.25` (mantener mientras no se migre EF a 10 — ver pin de SQLitePCLRaw en GUI.csproj).
- **Git**: el proyecto usa **git worktrees** de Claude Code en `.claude/worktrees/*`. Si editas en un worktree, los cambios NO aparecen en Visual Studio hasta hacer merge al repo principal.
- **Release**: `scripts/windows/Build-Release.ps1` publica el MSIX (lee la versión de `Package.appxmanifest`) y arma `artifacts/entrega-<versión>/` con `App\` (msix + dependencias x64), `Certificado\ArkonONE.cer`, `Instalar.ps1` y `LEEME.txt`, más el kit `artifacts/ArkonONE-<versión>-instalacion.zip` para enviar al cliente. Plantillas del instalador en `scripts/windows/entrega/` (versionadas en git; los .ps1/.txt van con BOM UTF-8 porque PowerShell 5.1 lee sin BOM como ANSI y los acentos/guiones largos rompen el parseo). El instalador pregunta si hay una base de datos previa (.db) y la adopta en `LocalState`.
- **Bootstrap vendor**: NO editar `wwwroot/lib/bootstrap/dist/css/bootstrap.min.css` (es archivo vendor). Overrides de tema van en `wwwroot/app.css`.
