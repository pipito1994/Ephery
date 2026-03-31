# Guía de Creación: Decal Multiply Shader (URP)

Dado que Unity utiliza su editor visual de nodos (Shader Graph) para crear materiales Decal altamente optimizados, no podemos importarlo solo con código C# sin romper su serialización interna. 

A continuación, tienes las instrucciones exactas paso-a-paso para ensamblar tu **Shader de Multiplicación**, el cual es el secreto para que el tatuaje se vea **integrado bajo la piel** en vez de como un sticker plano.

## 1. Configuración del Proyecto (Requisitos)
Asegúrate de que en las configuraciones de URP (tu archivo *UniversalRenderPipelineAsset*) tengas habilitada la opción de gráficos Decal.
1. Ve a `Edit > Project Settings > Graphics`.
2. Busca tu `Scriptable Render Pipeline Settings`.
3. Haz clic en él y, en la sección de **Renderer Feature**, asegúrate de tener agregado un **Decal Renderer Feature**. (Si no, dale al botón verde `+ Add Renderer Feature`).

## 2. Creación del Shader Graph
1. En tu pestaña *Project*, haz clic derecho en cualquier carpeta (ej. `Assets/Shaders/`).
2. Ve a `Create > Shader Graph > URP > Decal Shader Graph`.
3. Nombra el archivo: `MultiplyTattooDecal`.
4. Ábrelo haciendo doble clic.

## 3. Configurando el Graph Inspector
1. En la ventana del Shader Graph, abre el **Graph Inspector** (botón arriba a la derecha).
2. En la pestaña **Graph Settings**:
   - **Material Type**: `Decal`.
   - **Blend Mode**: Cambia esto a `Multiply` (Esto es **CRÍTICO** para el realismo, pues conservará las luces y sombras de la piel de la cámara).

## 4. Agregando las Propiedades (Blackboard)
En el panel Blackboard (a la izquierda), agrega variables usando el botón `+`:
1. `Texture2D`: Lámalo `Base Map`. (Su Reference *debe* llamarse `_BaseMap` explícitamente, pues así lo busca el C# `TattooPlacementController`).
2. `Color`: Lámalo `Tint Color`. Cambia su valor por defecto a `Negro (#000000)`.
3. `Float`: Lámalo `Global Brightness`. IMPORTANTE: **Su Reference debe llamarse exactamente `_GlobalLightingMultiplier`** y **asegúrate de marcar la casilla "Exposed" como falsa (desactivarla)**. Esto permite que el script `ARLightEstimator.cs` envíe la luz de la cámara al shader sin romper material instances. Valor por defecto: `1.0`.

## 5. Conectando los Nodos
Arrastra las tres propiedades al área de trabajo.

1. Añade un nodo `Sample Texture 2D`. Conecta el `Base Map` a la ranura predeterminada del *Sample Texture 2D*.
2. Haz un nodo `Multiply`. Multiplica la salida del nodo *Sample Texture 2D* por tu variable `Tint Color`.
3. **Módulo de Luz**: Haz otro nodo `Multiply`. Multiplica el resultado del nodo anterior por tu variable `Global Brightness`. Esto asegura que el tatuaje reaccione si la cámara está en la sombra.
4. Conecta este último resultado `Multiply` a la ranura **Base Color** del Master Stack (el nodo gigante a la derecha).
5. Conecta el canal **Alfa** (A) del `Sample Texture 2D` directamente a la ranura **Alpha** del Master Stack. (Esto hará que los blancos eliminados por nuestro script C# Job de AlphaKeying sean invisibles).
6. Presiona el botón **Save Asset** arriba a la izquierda.

## 6. Configuración Final y Setups de AR
1. Haz clic derecho sobre tu shader recién creado (`MultiplyTattooDecal`) y selecciona `Create > Material`. Bam. Tienes tu material Decal listo.
2. Crea un Empty Game Object `Create > Rendering > URP Decal Projector`, asigna tu material Decal a la casilla material dentro del Inspector de ese Decal.
3. Arrastra tu Decal Projector hacia tu ventana Projects para volverlo un **Prefab**. Bórralo de la escena.
4. Asigna ese **Prefab** a la variable `decalProjectorPrefab` del componente `TattooPlacementController`.
5. **Configurando Occlusión / Z-Fighting**: En la jerarquía de Unity, ve al componente hijo dentro de  `XR Origin -> Camera Offset -> Main Camera`.
6. Toca *Add Component* y busca **AR Occlusion Manager**. Habilita el Human Depth si apuntas a iOS, y la opción general de Environment Depth Mode para Android (ARCore).
7. Toca *Add Component* nuevamente, y anexa nuestro nuevo script **AR Light Estimator**.
