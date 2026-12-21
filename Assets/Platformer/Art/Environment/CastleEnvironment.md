# Ficha de los sprites del castillo

## Características solicitadas

- El nivel debe tener aspecto de castillo.
- Debe verse lava en los huecos del suelo.
- Las plataformas pueden parecer de roca.
- La lava debe moverse visualmente.
- Los pinchos deben sustituirse por alcantarillas con humo que sube.

## Recursos actuales

- `CastleInteriorBackground.png`: fondo panorámico del interior gótico del castillo, 2048 × 320 píxeles; vista más abierta del corredor de piedra tallada, con arcos, ventanas estrechas, pilastras, estandartes y luz cálida de antorchas. Se reduce a una paleta de 64 colores para conservar grupos de píxeles nítidos; cubre 64 × 10 unidades a 32 píxeles por unidad.
- `CastleEntranceDoor.png`: puerta cerrada de roble oscuro con bandas de hierro, arco de piedra y antorchas cálidas, 128 × 192 píxeles; se coloca detrás del jugador al inicio del nivel.
- `CastleRockTile.png`: bloque repetible de piedra azul grisácea, con juntas oscuras y bordes gastados, 64 × 64 píxeles.
- `CastleRockCap.png`: remate repetible para el borde superior de las plataformas, con reflejos fríos y cálidos, 64 × 16 píxeles.
- `CastleLava.asset`: lava roja y naranja con reflejos brillantes, 32 × 16 píxeles.
- `CastleLavaFlow.asset`: reflejos ondulados naranjas y amarillos sobre transparencia, 16 × 8 píxeles.
- `CastleSewerGrate.png`: rejilla horizontal de hierro oscuro encajada en piedra, con reflejos ámbar, 64 × 18 píxeles.
- `CastleSewerSmoke.asset`: nube irregular gris semitransparente, 32 × 32 píxeles.

Los cinco PNG se importan como Sprites de rectángulo completo, con pivote centrado, filtrado Point, sin mipmaps ni compresión. El fondo y la puerta usan 32 píxeles por unidad; las texturas de piedra y la rejilla usan 64 píxeles por unidad para conservar el mismo tamaño visual que los sprites anteriores. La piedra repite sus bordes; la rejilla y la puerta usan Clamp. En `Level1`, `Castle Interior Background` se dibuja detrás de la geometría; la puerta queda detrás del suelo, con la hoja a ras de su borde superior, y el suelo inicial se prolonga hasta detrás del collider invisible que limita el nivel. `CastleRockTile` y `CastleRockCap` visten el cuerpo y el borde de las plataformas. Los otros tres recursos son texturas generadas por `Assets/Platformer/Editor/PlatformerSceneGenerator.cs` mediante `GenerateLavaPixels`, `GenerateLavaFlowPixels` y `GenerateSewerSmokePixels`, y se guardan con `EnsureGeneratedSprite`. Usan filtrado Point, sin mipmaps y repetición; la lava, los reflejos y el humo tienen transparencia fuera de sus formas.

En `Level1`, cinco huecos contienen lava que elimina al jugador. Los reflejos de `CastleLavaFlow` se desplazan de lado a lado dentro de cada hueco y oscilan levemente en vertical, mientras que la capa base conserva el pulso de color. Las posiciones actuales de los huecos son x=5–6.5, 10.5–12, 18–19.5, 26.5–27.5 y 34.5–36.5. La muerte por contacto corresponde a `LavaHazard`, no al recurso visual.

Los antiguos grupos de pinchos se sustituyen por 16 rejillas de alcantarilla distribuidas por el castillo, con el borde superior a ras de la superficie del suelo para que no sobresalgan. Cada rejilla conserva un trigger que elimina al jugador; tres nubes grises recorren ciclos ascendentes, se desplazan ligeramente, se expanden y se desvanecen. La rejilla se importa desde `CastleSewerGrate.png`; el humo se genera en `GenerateSewerSmokePixels`. La animación y el comportamiento peligroso corresponden a `SewerVentHazard`.

Al cambiar el estilo visual o la distribución, conserva el castillo, las plataformas de roca y la lava visible salvo que el usuario pida cambiarlos. Mantén diferenciados los requisitos visuales y el comportamiento de los peligros.
