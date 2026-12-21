# Ficha de los sprites del castillo

## Características solicitadas

- El nivel debe tener aspecto de castillo.
- Debe verse lava en los huecos del suelo.
- Las plataformas pueden parecer de roca.

## Recursos actuales

- `CastleWall.asset`: muralla y torres de piedra oscura, con ventanas cálidas; 256 × 320 píxeles.
- `CastleRockTile.asset`: bloque repetible de roca, 32 × 32 píxeles.
- `CastleRockCap.asset`: superficie repetible de plataforma, 32 × 8 píxeles.
- `CastleLava.asset`: lava roja y naranja con reflejos brillantes, 32 × 16 píxeles.

Los cuatro recursos son texturas RGBA32 con un subasset Sprite de rectángulo completo, pivote centrado y 32 píxeles por unidad. Se generan en `Assets/Platformer/Editor/PlatformerSceneGenerator.cs` mediante `GenerateCastleWallPixels`, `GenerateRockTilePixels`, `GenerateRockCapPixels` y `GenerateLavaPixels`, y se guardan mediante `EnsureGeneratedSprite`. Usan filtrado Point, repetición de textura y sin mipmaps; la muralla y la lava tienen píxeles transparentes fuera de su forma, mientras que las dos texturas de roca son opacas.

En `Level1`, cinco huecos contienen lava que elimina al jugador y cuya superficie tiene un sutil pulso de color. Las posiciones actuales de los huecos son x=5–6.5, 10.5–12, 18–19.5, 26.5–27.5 y 34.5–36.5. La muerte por contacto corresponde a `LavaHazard`, no al recurso visual.

Al cambiar el estilo visual o la distribución, conserva el castillo, las plataformas de roca y la lava visible salvo que el usuario pida cambiarlos. Mantén diferenciados los requisitos visuales y el comportamiento de los peligros.
