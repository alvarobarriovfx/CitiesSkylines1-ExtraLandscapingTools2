# Análisis del proyecto: Extra Landscaping Tools (NaturalResourcesBrush)

> Documento de handoff para que otra IA retome el trabajo. Fecha: 2026-12-30.
> Proyecto: mod de Cities: Skylines 1, código C# (.NET 3.5), obsoleto/desactualizado.

## Qué es el mod

Extra Landscaping Tools (nombre interno del ensamblado: `NaturalResourcesBrush`). Añade herramientas de paisajismo a C:S1: canal (Ditch), arena (Sand), recursos naturales (Resource), agua (Water) y herramientas de terreno extendidas (Terrain), todas con pincel configurable (tamaño/fuerza/textura), modo single/brush y undo. Funciona parcheando las herramientas del juego mediante detours.

## Arquitectura

El mod NO reemplaza herramientas: usa una librería propia de redirección por reflexión (`RedirectionFramework`) para sustituir métodos de clases del juego en runtime. Frameworks internos incluidos en el propio proyecto: redirección, traducción XML, opciones y carga de plugins de terceros vía API.

### Ciclo de vida (LoadingExtension.cs — punto de entrada lógico)

1. `OnCreated`: según opciones del usuario, despliega (`Redirector<X>.Deploy()`) los detours de herramientas/paneles. Registra traducciones de botones (LANDSCAPING/DITCH/SAND) en el LocaleManager del juego. Llama a `Plugins.Initialize()` (carga plugins externos vía API).
2. `OnLevelLoaded`: obtiene `ToolsModifierControl.toolController`, crea y añade las herramientas extra (`SetUpExtraTools` / `AddExtraToolsToController`), inicializa `LandscapingPanelDetour` e engancha eventos de visibilidad de `BeautificationPanel` para ocultar el panel de pincel al cambiar de panel.
3. `OnLevelUnloading` / `OnReleased`: revierte todos los detours, libera paneles cacheados y `Plugins.Dispose()`.

## Inventario de archivos (qué hace cada uno)

### Raíz
| Archivo | Qué hace |
|---|---|
| `NaturalResourcesBrush.csproj` | Proyecto .NET Framework 3.5; referencia assemblies del juego (Colossal Framework, ICities); salida `NaturalResourcesBrush.dll` |
| `Properties/AssemblyInfo.cs` | Metadatos del ensamblado (versión 1.4, título "Natural Resources Brush") |
| `README.md`, `.gitattributes`, `.gitignore` | Documentación y config git |

### NaturalResourcesBrush/ (raíz del código)
| Archivo | Qué hace |
|---|---|
| `Mod.cs` | Entrada del mod: registra `LoadingExtension` y carga `Mod.translation` (TranslationFramework) |
| `LoadingExtension.cs` | Orquestador: despliega/revierte detours según opciones, registra herramientas extra, traducciones, plugins |
| `Options.cs` | Clase de opciones del mod (activar/desactivar cada herramienta) |
| `OptionsWrapper.cs` | Acceso estático genérico a las opciones |
| `NaturalResourcesBrush.cs` | `SetUpExtraTools` / `AddExtraToolsToController`: crea y registra las herramientas del mod en el ToolController |
| `NaturalResourcesTool.cs` | Herramienta base de recursos naturales del terreno |
| `ToolBase.cs` | Clase base de las herramientas del mod (pincel, tamaño, fuerza, undo) |
| `ToolController.cs` | Helper sobre `ToolsModifierControl` del juego |
| `Brushes.cs` | Definición de pinceles (texturas de forma) |
| `DitchTool.cs` | Herramienta canal (drenar/canalizar terreno) |
| `SandTool.cs` | Herramienta arena/playa |
| `ResourceTool.cs` | Herramienta de recursos naturales |
| `WaterTool.cs` | Herramienta de agua (nivel de agua, malla de fuente) |
| `TerrainTool.cs` | Herramienta de terreno extendida (elevar/rebajar/alisar; modos brush/single) |

### API/
| Archivo | Qué hace |
|---|---|
| `ModAPI.cs` | API pública para mods/plugins terceros: SetStrength/SetSize/SetBrush, SupportsSingle, etc. |

### Plugins/
| Archivo | Qué hace |
|---|---|
| `Plugins.cs` | Carga plugins externos que usan la API: `Initialize/Dispose`, `SetStrength/SetSize/SetBrush`, `SupportsSingle` |

### Detours/ ( parchean clases del juego vía RedirectionFramework )
| Archivo | Qué hace |
|---|---|
| `TerrainToolDetour.cs` | Redirige `ProcessInput` de `TerrainTool`: pincel, modo, undo del mod. Guarda estado estático (`m_startPosition`, `m_sizeMode`, `Undo`) |
| `LandscapingPanelDetour.cs` | Panel de paisajismo: añade botones Ditch/Sand |
| `TerrainPanelDetour.cs` | Panel de terreno: control de visibilidad del panel de pincel |
| `BeautificationPanelDetour.cs` | Al elegir árbol/prop: fuerza modo Single y muestra el panel de pincel del mod |
| `WaterToolDetour.cs` | Reescribe `Awake`: shader/malla de agua personalizada; auto-revierte tras el primer Awake |
| `TreeToolDetour.cs` | Redirige `OnToolGUI`: ratón del pincel de árboles (distancia mínima según fuerza) |
| `BrushOptionPanelDetour.cs` | Redirige setters de tamaño/fuerza y selección de pincel del panel para incluir herramientas del mod y plugins |
| `LevelHeightOptionPanelDetour.cs` | Sincroniza slider de altura con la posición guardada por TerrainToolDetour |
| `UndoTerrainOptionPanelDetour.cs` | Redirige el botón undo de terreno al undo del mod |

### OptionsFramework/
| Archivo | Qué hace |
|---|---|
| `OptionsManager.cs` | Gestiona la UI de opciones (panel, checkboxes) |
| (Options.cs/OptionsWrapper.cs también viven en la raíz del mod) | |

### RedirectionFramework/ (librería de detours por reflexión)
| Archivo | Qué hace |
|---|---|
| `Redirector.cs` | `Deploy()/Revert()`: sustituye métodos del juego por los marcados `[RedirectMethod]` vía reflexión/IL |
| `RedirectMethodAttribute.cs` | Marca el método a redirigir |
| `RedirectReverseAttribute.cs` | Marca el método inverso (para no perder el original) |
| `RedirectAttribute.cs` | Redirección a nivel de clase |
| `RedirectorBase.cs` | Base para escribir detours |
| `Attributes/RedirectorAttribute.cs` | `[TargetType(typeof(X))]`: declara qué clase del juego parchea el detour |

### TranslationFramework/ (localización del mod)
| Archivo | Qué hace |
|---|---|
| `Translation.cs` | Carga XML de `Locale/`, traduce según idioma del juego (`GetTranslation`, fallback "en") |
| `Language.cs` | Modelo XML del idioma (diccionario ID→texto) |
| `TranslatableAttribute.cs` | `[Translatable("ID")]` para campos traducibles |
| `Util.cs` | Ruta del ensamblado del mod para localizar `Locale/` |

### Resources/
| Archivo | Qué hace |
|---|---|
| `Resources.cs` / `Resources.xml` | Definición de recursos naturales (tipos y valores que maneja ResourceTool) |

### Utils/
| Archivo | Qué hace |
|---|---|
| `Util.cs` | `GetPrivate<T>` (acceso reflexión a campos/medotos privados del juego), `AddLocale` (registra strings en LocaleManager), `Load<T>` (carga assets del juego) |

## Patrones clave a tener en cuenta

- **Detours + reflexión**: casi todo el código usa `BindingFlags.NonPublic` para tocar campos/métodos privados del juego (p. ej. `m_mouseLeftDown`, `m_BrushSizeSlider`, `m_CachedPanels`). Frágil ante actualizaciones del juego.
- **Opciones**: `OptionsWrapper<Options>.Options.X` decide qué detours se despliegan; si una opción está off, su detour no se registra.
- **Plugins/API**: `Plugins.cs` carga mods externos que usan `ModAPI`; `BrushOptionPanelDetour` los notifica (SetStrength/SetSize/SetBrush/SupportsSingle) con try/catch.
- **Traducciones**: IDs `ELT_*` en XML de `Locale/`; también se inyectan en el LocaleManager del juego para los botones.
- **Estado estático**: `TerrainToolDetour` guarda estado de la herramienta en campos estáticos (`m_startPosition`, `m_sizeMode`, `lastAllowedMousePosition`) porque el juego recrea herramientas; hay `Dispose()` para limpiarlo.

## Estado del análisis / pendientes

- Análisis completado: inventario de todos los archivos con su función.
- Actualizado y compilado para 1.17.1-f4 (ver sección siguiente). **Pendiente: probar en juego.**
- El usuario (Álvaro) tiene un mod similar mantenido (cities-skylines-1-mods) — contexto de referencia.

## Actualización a Cities: Skylines 1.17.1-f4 (2026-12-30)

### Build
- Submódulos `OptionsFramework` y `RedirectionFramework` restaurados desde GitHub (ramas `customization/Skylines-NaturalResourcesBrush`; commits `d9a330a` y `ed5f747`). Las carpetas estaban vacías en disco.
- `NaturalResourcesBrush.csproj` migrado a SDK-style `net35` con `GameDir=D:\Games\Cities Skylines 1.17`. `dotnet build -c Release` compila contra los DLLs de 1.17 y despliega a `Files\Mods\NaturalResourcesBrush` (dll + Locale).
- Verificación por reflexión (MetadataLoadContext) contra `Assembly-CSharp.dll` instalado: los 41 métodos `[RedirectMethod]`/`[RedirectReverse]` de los 9 detours existen con firma compatible; también los campos accedidos por nombre (`m_UndoKey`, `m_BrushSizeSlider`, `m_Tools`, `m_CachedPanels`…). Herramienta en `%LOCALAPPDATA%\hermes\cache\scratch\redirect-check`.

### Cambios de compatibilidad (Fases B y C)
- `TerrainToolDetour`: `ApplyBrush` portado de 1.17 (buffer temporal + randomizer, `finalHeights` en Shift, `UpdateArea` con margen ±2); `OnDisable` cierra el trazo en curso; `OnToolLateUpdate` fija `ToolBase.OverrideInfoMode=false`. Se mantiene SIN coste ni buffer de tierra (herramienta creativa, decisión del usuario) y las variantes propias: modo Single/Brush, Ditch (`isDitch`), estado estático y undo propio.
- `BeautificationPanelDetour`: añadida rama `TransportInfo` de 1.17; árbol/prop fuerzan `Mode.Single` como en 1.17; se conserva el brush panel del mod.
- `BrushOptionPanelDetour`: `SetBrushSize`/`ProcessKeyEvent` con la semántica de 1.17; corregido el check invertido de `PropTool` en `OnMouseDown`.
- `LandscapingPanelDetour`: muestra/oculta el `LandscapingOptionPanel` nuevo de 1.17 (presets de pincel); guard de `TerrainManager.m_properties == null` en `SpawnEntry` (issue #20 upstream).
- `TreeToolDetour`: guard `m_prefab != null` y precedencia del `if` corregida.
- `LoadingExtension`: handler de visibilidad de `BeautificationPanel` cacheado (el `-=` con lambda nueva nunca desuscribía).

### Pendiente (Fase D — pruebas en juego del usuario)
- Arrancar con el mod y revisar `Cities_Data\output_log.txt` (sin excepciones de NaturalResourcesBrush; carga de partida sin quedarse al 99 %).
- Checklist: pestaña Landscaping (Ditch/Sand + panel nuevo de presets), BrushPanel y su posición en pantalla, tamaño/fuerza y teclas, modo single, undo, shift/level/soften/slope, árbol/prop, water tool, resource tool, guardar/cargar/salir.
