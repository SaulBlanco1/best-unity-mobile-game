# Ficha del sprite del jugador gamer

## Características solicitadas

- El jugador es un prototipo de gamer.
- Es regordete y se le ve un poco de barriga por debajo del polo apretado.
- Lleva pantalones de pijama y zapatillas de andar por casa.
- Tiene animaciones para moverse y saltar.

## Recursos actuales

Todos los fotogramas son sprites PNG transparentes de 32 × 48 píxeles ubicados en `../Resources/PlayerSprites/`:

- `GamerPlayerIdle.png`: pose quieta.
- `GamerPlayerWalk_0.png` a `GamerPlayerWalk_3.png`: cuatro fotogramas de movimiento, en orden numérico.
- `GamerPlayerJump_0.png` a `GamerPlayerJump_3.png`: cuatro fotogramas de salto, en orden numérico.

Unity importa los sprites con filtrado Point. `PlatformerPlayerController` selecciona los fotogramas según el estado del jugador. Mantén los rasgos indicados en todas las poses. La petición original no especificó colores exactos, detalles faciales ni la temporización de la animación.
