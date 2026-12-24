# Changelog

## 1.1.0 - 2026-12-24

- Interruptor **Round pad** en la ventana (apagado por defecto, guardado en las preferencias del editor, no en el proyecto): el
  recuadro inclina el teléfono en cono, con la dirección desde el centro como hacia dónde se inclina y la distancia como
  cuánto (hasta 60°). Un círculo en el recuadro da un círculo de inclinación, como un teléfono real girado en círculo; con
  el recuadro cuadrado, que sigue igual, las diagonales se inclinan menos (a 45°, el radio de una sombra que va por la
  cuarta potencia de la inclinación queda en 0,90). El punto, el disco y la línea «Tilt» de la ventana siguen la
  inclinación en cono. Nuevos `TiltMath.PadTilt`, `TiltMath.ConeTilt` y `TiltMath.ConeOf`; `Tilt`, los sensores y las
  muestras no cambian.
## 1.0.0 - 2026-11-20

- Primera versión: la ventana **Window → Analysis → Tilt Simulator** y la API `TiltSimulator`. Sensores virtuales del
  Input System (`AttitudeSensor`, `GravitySensor`, `Gyroscope`, `Accelerometer`), tres formas de sostener el teléfono,
  sensores a elección, valores en los ejes del dispositivo según la orientación de la pantalla y respuesta a la
  frecuencia de muestreo. Incluye el ejemplo **Tilt Demo**.
