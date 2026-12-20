# Salto de Aventura

Prototipo jugable de plataformas 2D para Unity 6 (6000.7.1f1).

## Ejecutar

1. Abre el proyecto con Unity. Al importar los scripts se crean las escenas `Assets/Platformer/Scenes/MainMenu.unity` y `Level1.unity`, y se añaden a Build Settings.
2. Si no se generan automáticamente, guarda o cierra cualquier escena llamada `Untitled` y usa **Tools > Plataformas 2D > Crear escenas del juego**.
3. Abre `MainMenu` y pulsa Play.

El proyecto conserva la escena original `GetStarted_Scene`; el juego nuevo arranca desde el menú.

## Controles

- Mover: `A`/`D` o flechas izquierda/derecha (también stick izquierdo de mando).
- Saltar: `Espacio`, `W`, flecha arriba o botón principal del mando.
- Tocar los pinchos o caer fuera del escenario devuelve al punto de inicio.
- Al cruzar la puerta se guarda el nivel completado; puedes volver al menú o repetirlo.
- El menú de opciones ajusta y guarda el volumen general entre sesiones.
