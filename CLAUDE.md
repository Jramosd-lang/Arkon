# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Proyecto

Arkon-ONE: ERP de escritorio/móvil para una empresa colombiana de bordado. Aplicación **.NET MAUI Blazor Hybrid** con SQLite embebido. UI en español.

## Build / Run

```bash
# Restore en orden correcto (evita contaminación de assets entre TFMs)
dotnet restore Arkon-ONE/GUI.csproj -p:TargetFrameworks=net10.0-windows10.0.19041.0
dotnet restore LogicaNegocio/LogicaNegocio.csproj
dotnet restore Entidades/Entidades.csproj
dotnet restore AccesoDatos/AccesoDatos.csproj

# Build Windows (si NO tienes workload android/ios instalado, override TargetFrameworks + --no-restore)
dotnet build Arkon-ONE/GUI.csproj -p:TargetFrameworks=net10.0-windows10.0.19041.0 --no-restore

# Run (Windows)
dotnet run --project Arkon-ONE/GUI.csproj -f net10.0-windows10.0.19041.0

# Libs (net10.0)
dotnet build AccesoDatos/AccesoDatos.csproj
dotnet build LogicaNegocio/LogicaNegocio.csproj
dotnet build Entidades/Entidades.csproj
```

**Gotcha de restore**: `dotnet build` hace restore implícito que propaga el TFM override del GUI a las libs y regenera sus `obj/project.assets.json` solo-windows → error `NETSDK1005: project.assets.json no tiene un destino para net10.0`. Si ocurre, re-restaura las libs en orden (GUI primero, luego las 3 libs) y compila con `--no-restore`. El restore de la solución completa falla si no tienes el workload android instalado (`NETSDK1147`).

**Gotcha NU1012**: en el restore del GUI el override debe pasarse como `-p:TargetFrameworks=...` (forma corta). Con `-property:TargetFrameworks=...` el override NO se aplica y el assets queda con los 4 TFMs → error `NU1012: plataforma no está presente para net10.0-android...` al compilar. Si Visual Studio muestra esa pared de errores (`Entidades no referenciado`, `AspNetCore no existe`, componentes Radzen/NavLink no encontrados), es obj contaminado: borra los `obj/`+`bin/` de los 4 proyectos y repite la secuencia de restore de arriba.

Solución: `Arkon-ONE.slnx` (formato slnx, no sln). Visual Studio 2022 17.14+ requerido.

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
- **Bootstrap vendor**: NO editar `wwwroot/lib/bootstrap/dist/css/bootstrap.min.css` (es archivo vendor). Overrides de tema van en `wwwroot/app.css`.
