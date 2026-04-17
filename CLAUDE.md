# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Proyecto

Arkon-ONE: ERP de escritorio/móvil para una empresa colombiana de bordado. Aplicación **.NET MAUI Blazor Hybrid** con SQLite embebido. UI en español.

## Build / Run

```bash
# Build (Windows dev loop)
dotnet build Arkon-ONE/GUI.csproj -f net10.0-windows10.0.19041.0

# Build todos los target frameworks (android/ios/maccatalyst/windows)
dotnet build Arkon-ONE/GUI.csproj

# Run (Windows)
dotnet run --project Arkon-ONE/GUI.csproj -f net10.0-windows10.0.19041.0

# Libs (net8.0 por defecto via SDK implícito del .csproj)
dotnet build AccesoDatos/AccesoDatos.csproj
dotnet build LogicaNegocio/LogicaNegocio.csproj
dotnet build Entidades/Entidades.csproj
```

Solución: `Arkon-ONE.slnx` (formato slnx, no sln). Visual Studio 2022 17.14+ requerido.

No hay test project. No hay linter configurado.

## Arquitectura

Cuatro proyectos en capas clásicas:

- **Entidades/** — POCOs de EF Core. Modela dominio colombiano: `Paises`, `Departamentos`, `Ciudades`, `ZonasHorarias`, `Direcciones` normalizadas; clientes/proveedores con direcciones múltiples; `OrdenesTrabajo` + `ItemsOrdenTrabajo` (ventas/bordados); `OrdenesCompra` + `ItemsOrdenCompra` + `RecepcionesCompra`; `Productos` con `VariantesProductos` y `ExistenciasInventario` por `Ubicaciones`; `MovimientosInventario` para trazabilidad; `ConfiguracionEmpresa` (IVA, datos fiscales).
- **AccesoDatos/** — `SistemaGestionContext` (DbContext SQLite). `Contexto/` contiene fluent config + seed data (catálogos colombianos, roles, usuario admin inicial). `docker/` existe pero SQLite es el runtime real.
- **LogicaNegocio/** — Servicios inyectados como **Transient** (ver `MauiProgram.cs`): `ProductoService`, `ClienteService`, `UsuarioService`, `OrdenTrabajoService`, `InventarioService`, `CajaService`, `DashboardService`, `CategoriaService`, `EmpresaService`. `GlobalState` es **Singleton** y guarda `UsuarioActual` para sesión. DTOs en `DTOs/`, contratos en `Interfaces/`.
- **Arkon-ONE/** — Host MAUI. `MauiProgram.cs` registra EF + servicios y llama `db.Database.EnsureCreated()` al inicio. `MainPage.xaml` monta `BlazorWebView`. Rutas Blazor en `Components/Pages/`: `Home`, `Ventas`, `Pedidos`, `Cotizaciones`, `Clientes`, `Inventario`, `Caja`, `Metricas`, `Configuracion`, `Auth/`. Layout en `Components/Layout/` (NavMenu + MainLayout). CSS global en `wwwroot/app.css` + Bootstrap.

## Patrones y gotchas

- **DB schema changes**: no hay migraciones. El contexto usa `EnsureCreated()`. Si cambias entidades, el esquema NO se actualiza — debes borrar el archivo `arkon_one.db` en `FileSystem.AppDataDirectory` (Windows: `%LOCALAPPDATA%\Packages\...\LocalState\arkon_one.db` o similar por plataforma) o añadir temporalmente `db.Database.EnsureDeleted()` antes de `EnsureCreated()` en `MauiProgram.cs`.
- **Auth**: `GlobalState.UsuarioActual` (Singleton). Las páginas verifican sesión inyectando `GlobalState`. No hay tokens ni ASP.NET Identity.
- **Moneda/IVA**: leídos desde `ConfiguracionEmpresa` vía `EmpresaService`. No hardcodear `0.19m` — consultar la entidad.
- **Ventanas/Modales**: se hacen con divs `.overlay` + `.modal` en Blazor, no con `IDialogService`. No hay librería de componentes (no MudBlazor, no Radzen).
- **Razor + inline styles**: muchas páginas tienen bloques `<style>` inline y `style="..."` atributo por atributo. Cuidado con duplicar el atributo `style` en un mismo elemento (causa error de compilación `RZ10007`).
- **Target framework**: GUI es `net10.0-*`, libs son `net8.0` (SDK implícito). EF Core `8.0.25` en todos.
- **Git**: el proyecto usa **git worktrees** de Claude Code en `.claude/worktrees/*`. Si editas en un worktree, los cambios NO aparecen en Visual Studio hasta hacer merge al repo principal.
