# Realidad aumentada con marcador

Escena independiente: `Assets/MarkerARDemo/Scenes/MarkerAR.unity`.
Versión preparada: Unity 6000.6.4f1, AR Foundation 6.6.2, URP 17.6, Input System.
Se conserva `Assets/Scenes/SampleScene.unity` sin modificar.

## Probar

1. Abre MarkerAR.unity y pulsa Play. En el editor se activa una vista de prueba
   claramente identificada: muestra una estación PC3D, giro, escala, reinicio,
   información y sonido. Esta vista NO reconoce imágenes con la webcam.
2. Para reconocimiento real compila para un iPhone/iPad compatible con ARKit
   o un Android compatible con ARCore. Ambos proveedores ya están en este proyecto.
3. Usa la cámara trasera y concede permiso de cámara a la aplicación.
4. Imprime `Markers/PC3D_Marker.png` a 20 cm de ancho por 13,75 cm de alto,
   sin recortar, deformar ni añadir márgenes DENTRO de esa medida. También puedes
   mostrarla en otra pantalla a ese tamaño para una primera prueba, evitando reflejos.
5. Enfoca toda la imagen, con luz uniforme. El objeto aparece al recibir Tracking.
   Se oculta al perder el seguimiento y reaparece al recuperar el marcador.

## Contenido

- Biblioteca PC3DReferenceImages: una imagen llamada PC3D_ATLAS, ancho 0,20 m.
- AR Session y XR Origin con cámara trasera, ARCameraBackground y seguimiento de imagen.
- Prefab PC3DContent: modelo estilizado original, etiqueta en el mundo y audio espacial.
- Siete botones con referencias persistentes, compatibles con el nuevo Input System.
- Margen seguro para teléfonos con notch y rotación de pantalla.
- Modelo reutilizable: sustituye contentPrefab en Marker AR Experience por tu prefab,
  con origen en la base, escala en metros y eje Y hacia arriba.

## Exportar a otro proyecto

`Tools > Marker AR > Validar y exportar paquete` genera
`Exports/MarkerARDemo.unitypackage` en la raíz del proyecto.
El paquete incluye la escena, scripts, prefab, materiales, imagen y audio propios.
No incluye los paquetes de Unity ni las configuraciones globales de otro proyecto.

En el proyecto de destino instala AR Foundation, ARKit o ARCore, XR Core Utils,
XR Plug-in Management, Input System y uGUI en versiones compatibles. Usa URP,
añade ARBackgroundRendererFeature al renderer y habilita el proveedor XR para
la plataforma. Activa Input System y añade la escena al perfil de compilación.

## Compilar para un teléfono

En File > Build Profiles abre `Settings/MarkerAR_iOS.asset`, que ya incluye
solo MarkerAR.unity. También puedes usar Tools > Marker AR > Exportar app iOS
para Xcode, que compila explícitamente solo esta escena. Usa iOS Device SDK,
no el simulador de iPhone, para comprobar la cámara AR en un dispositivo real.
Exporta el proyecto Xcode y selecciona tu equipo de firma en Xcode.
No se ha firmado ni instalado esta aplicación en un teléfono desde este ejemplo.

Para Android hace falta instalar Android Build Support en Unity Hub, habilitar
ARCore para Android y compilar el APK. No se cambia de plataforma automáticamente.

## Notas

El tutorial original utiliza Unity 2021.3; esta implementación usa las API de
AR Foundation 6.6, especialmente trackablesChanged. La vista 3D no es un simulador
de hardware ni una réplica de marcas comerciales. El sonido es un tono original,
no una narración. El reconocimiento real debe validarse en el dispositivo final.

Referencia: https://docs.unity3d.com/Packages/com.unity.xr.arfoundation@6.3/manual/features/image-tracking/artrackedimagemanager.html
