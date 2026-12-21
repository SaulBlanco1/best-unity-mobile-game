# Ficha del sprite del jugador gamer

## Características solicitadas

- El jugador es un prototipo de gamer.
- Es regordete y se le ve un poco de barriga por debajo del polo apretado.
- Lleva pantalones de pijama y zapatillas de andar por casa.
- Tiene animaciones para moverse y saltar.

## Recursos actuales

Todos los fotogramas son sprites PNG RGBA transparentes de 32 × 48 píxeles ubicados en `../Resources/PlayerSprites/`:

- `GamerPlayerIdle.png`: pose quieta.
- `GamerPlayerWalk_0.png` a `GamerPlayerWalk_3.png`: cuatro fotogramas de movimiento, en orden numérico.
- `GamerPlayerJump_0.png` a `GamerPlayerJump_3.png`: cuatro fotogramas de salto, en orden numérico.

`PlatformerPlayerController` selecciona los fotogramas según el estado del jugador; los sufijos numéricos indican el orden de cada secuencia.

## Importación

Los nueve archivos usan tipo Sprite (Single), PPU 32, pivote centrado (0.5, 0.5), filtrado Point, alfa transparente, sin mipmaps y sin compresión. Las dimensiones, opciones de importación y transparencia son iguales en los nueve `.meta`.

No hay un generador de origen registrado para estos PNG; se mantienen como recursos versionados en el proyecto. La petición original no especificó colores exactos, detalles faciales ni la temporización de la animación.
