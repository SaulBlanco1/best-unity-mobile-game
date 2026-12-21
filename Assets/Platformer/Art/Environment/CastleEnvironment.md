# Ficha de los sprites del castillo

## Características solicitadas

- El nivel debe tener aspecto de castillo.
- Debe verse lava en los huecos del suelo.
- Las plataformas pueden parecer de roca.
- La lava debe moverse visualmente.
- Los pinchos deben sustituirse por alcantarillas con humo que sube.

## Recursos actuales

- `CastleWall.asset`: muralla y torres de piedra oscura, con ventanas cálidas; 256 × 320 píxeles.
- `CastleRockTile.asset`: bloque repetible de roca, 32 × 32 píxeles.
- `CastleRockCap.asset`: superficie repetible de plataforma, 32 × 8 píxeles.
- `CastleLava.asset`: lava roja y naranja con reflejos brillantes, 32 × 16 píxeles.
- `CastleLavaFlow.asset`: reflejos ondulados naranjas y amarillos sobre transparencia, 16 × 8 píxeles.
- `CastleSewerGrate.asset`: rejilla metálica oscura con barras grises, 32 × 12 píxeles.
- `CastleSewerSmoke.asset`: nube irregular gris semitransparente, 32 × 32 píxeles.

Los siete recursos son texturas RGBA32 con un subasset Sprite de rectángulo completo, pivote centrado y 32 píxeles por unidad. Se generan en `Assets/Platformer/Editor/PlatformerSceneGenerator.cs` mediante `GenerateCastleWallPixels`, `GenerateRockTilePixels`, `GenerateRockCapPixels`, `GenerateLavaPixels`, `GenerateLavaFlowPixels`, `GenerateSewerGratePixels` y `GenerateSewerSmokePixels`, y se guardan mediante `EnsureGeneratedSprite`. Usan filtrado Point, repetición de textura y sin mipmaps; la muralla, la lava, los reflejos y el humo tienen píxeles transparentes fuera de su forma, mientras que las dos texturas de roca y la rejilla son opacas.

En `Level1`, cinco huecos contienen lava que elimina al jugador. Los reflejos de `CastleLavaFlow` se desplazan de lado a lado dentro de cada hueco y oscilan levemente en vertical, mientras que la capa base conserva el pulso de color. Las posiciones actuales de los huecos son x=5–6.5, 10.5–12, 18–19.5, 26.5–27.5 y 34.5–36.5. La muerte por contacto corresponde a `LavaHazard`, no al recurso visual.

Los antiguos grupos de pinchos se sustituyen por 16 rejillas de alcantarilla distribuidas por el castillo. Cada rejilla conserva un trigger que elimina al jugador; tres nubes grises recorren ciclos ascendentes, se desplazan ligeramente, se expanden y se desvanecen. Los aspectos de la rejilla y el humo se generan en `GenerateSewerGratePixels` y `GenerateSewerSmokePixels`; la animación y el comportamiento peligroso corresponden a `SewerVentHazard`.

Al cambiar el estilo visual o la distribución, conserva el castillo, las plataformas de roca y la lava visible salvo que el usuario pida cambiarlos. Mantén diferenciados los requisitos visuales y el comportamiento de los peligros.
