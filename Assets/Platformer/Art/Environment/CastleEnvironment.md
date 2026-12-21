# Ficha de los sprites del castillo

## Características solicitadas

- El nivel debe tener aspecto de castillo.
- Debe verse lava en los huecos del suelo.
- Las plataformas pueden parecer de roca.
- La lava debe moverse visualmente.
- Los pinchos deben sustituirse por alcantarillas con humo que sube.

## Recursos actuales

- `CastleInteriorBackground.png`: fondo panorámico del interior gótico del castillo, 2048 × 320 píxeles; corredor de piedra tallada con arcos, ventanas estrechas, pilastras, estandartes y luz cálida de antorchas. Se reduce a una paleta de 64 colores y se amplía con vecino más próximo para conservar grupos de píxeles nítidos; cubre 64 × 10 unidades a 32 píxeles por unidad.
- `CastleRockTile.asset`: bloque repetible de roca, 32 × 32 píxeles.
- `CastleRockCap.asset`: superficie repetible de plataforma, 32 × 8 píxeles.
- `CastleLava.asset`: lava roja y naranja con reflejos brillantes, 32 × 16 píxeles.
- `CastleLavaFlow.asset`: reflejos ondulados naranjas y amarillos sobre transparencia, 16 × 8 píxeles.
- `CastleSewerGrate.asset`: rejilla metálica oscura con barras grises, 32 × 12 píxeles.
- `CastleSewerSmoke.asset`: nube irregular gris semitransparente, 32 × 32 píxeles.

El PNG del fondo se importa como Sprite de rectángulo completo, con pivote centrado, filtrado Point, repetición, sin mipmaps ni compresión y 32 píxeles por unidad. En `Level1`, el objeto `Castle Interior Background` lo dibuja detrás de la geometría del nivel, a lo largo de 64 × 10 unidades. Los otros seis recursos son texturas RGBA32 con un subasset Sprite de rectángulo completo y pivote centrado; se generan en `Assets/Platformer/Editor/PlatformerSceneGenerator.cs` mediante `GenerateRockTilePixels`, `GenerateRockCapPixels`, `GenerateLavaPixels`, `GenerateLavaFlowPixels`, `GenerateSewerGratePixels` y `GenerateSewerSmokePixels`, y se guardan mediante `EnsureGeneratedSprite`. Usan filtrado Point, repetición de textura y sin mipmaps; la lava, los reflejos y el humo tienen píxeles transparentes fuera de su forma, mientras que las dos texturas de roca y la rejilla son opacas.

En `Level1`, cinco huecos contienen lava que elimina al jugador. Los reflejos de `CastleLavaFlow` se desplazan de lado a lado dentro de cada hueco y oscilan levemente en vertical, mientras que la capa base conserva el pulso de color. Las posiciones actuales de los huecos son x=5–6.5, 10.5–12, 18–19.5, 26.5–27.5 y 34.5–36.5. La muerte por contacto corresponde a `LavaHazard`, no al recurso visual.

Los antiguos grupos de pinchos se sustituyen por 16 rejillas de alcantarilla distribuidas por el castillo. Cada rejilla conserva un trigger que elimina al jugador; tres nubes grises recorren ciclos ascendentes, se desplazan ligeramente, se expanden y se desvanecen. Los aspectos de la rejilla y el humo se generan en `GenerateSewerGratePixels` y `GenerateSewerSmokePixels`; la animación y el comportamiento peligroso corresponden a `SewerVentHazard`.

Al cambiar el estilo visual o la distribución, conserva el castillo, las plataformas de roca y la lava visible salvo que el usuario pida cambiarlos. Mantén diferenciados los requisitos visuales y el comportamiento de los peligros.
