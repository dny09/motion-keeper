# Motion Keeper 3D — 0.1.0

El proyecto Unity es la versión principal de Motion Keeper. La portada redirige a `3d/`.

## Abrir y jugar

1. Instala Unity Hub y Unity **6000.0.87f1 (Unity 6.0 LTS)**, o una revisión compatible de 6000.0. Para publicar en navegador agrega Web Build Support.
2. Clona este repositorio. En Unity Hub elige Add / Add project from disk y selecciona la carpeta `unity`, no la raíz.
3. En la primera importación, el editor genera `Assets/Scenes/MotionKeeper.unity`. Si no se abre automáticamente, usa **Motion Keeper > Preparar escena**.
4. Presiona Play. La cancha, portero, balón, cámara y rival se crean en ejecución. La escena editada sólo contiene el controlador inicial.

### Sesión

Pulsa **P** o toca **Sesión** para pausar, elegir modo, dificultad, clima y sonido. **Volver** reanuda la partida. **Iniciar sesión** comienza una nueva. Con **F3** entrenas tiros libres y con **F4** disparos de máquina. Cada serie tiene 18 tiros. Tras un blocaje puedes despejar o esperar seis segundos. Los récords se guardan por modo, clima y dificultad en el dispositivo.

En WebGL, activa el mando pulsando un botón. Usa la palanca izquierda para moverte, la derecha para apuntar, B/Círculo para cargar y soltar, RT/R2 para atajar con ayuda y Opciones para pausar. En Tiro libre y Máquina se puede activar la cámara voluntariamente. Centra el torso y muestra ambas manos. MediaPipe descarga el detector y el modelo desde jsDelivr y Google. El navegador procesa el vídeo localmente.

### Controles (teclado)

- Flechas: avanzar, regresar y desplazarse lateralmente.
- QWE / ASD / ZXC: nueve direcciones al tener el balón; sin posesión, estirada (S para sujetar).
- 1: lateral controlado; 2: bote pronto; 3: frontal bombeado; 4: lateral tendido.
- Mantén Espacio para cargar; suelta para despejar. Sin balón, Espacio realiza un lance.
- F1: práctica de despejes; F2: GK vs GK contra CPU, primero a tres goles; R: reiniciar.
- V o el botón **VISTA**: recorrer **Detrás → Lado: cancha → Lado: seguir**. La vista de cancha es fija. La de seguimiento se desplaza suavemente hacia el balón y ajusta la distancia para mantener ambas porterías y el campo en pantalla.
- `−` / `+` (también teclado numérico) o los botones **ZOOM**: alejar y acercar la cámara en pasos de 10 %, entre 40 % y 200 %. En las cámaras manuales el 100 % equivale al antiguo 140 %. En **Lado: seguir**, el 100 % es el encuadre más cercano que conserva toda la cancha. Por encima de 100 %, la cámara sigue el balón de cerca y puede recortar las porterías.
- Al cambiar de modo, el zoom vuelve a 100 %. Para ver toda la cancha en Práctica o GK vs GK, selecciona **Lado: seguir** al 100 % o menos.
- Los tiros y rebotes dejan una estela breve que se desvanece al perder velocidad y se borra al atrapar el balón.
- En la cámara lateral, las flechas se orientan con la pantalla: izquierda/derecha desplazan al portero horizontalmente y arriba/abajo lo alejan o acercan a la cámara.

### Ayuda al defensor

En **Sesión → Reacción** puedes cambiar la ayuda sin reiniciar la partida. Pulsa **Volver** para continuar. **Más tiempo** (predeterminado) baja la velocidad al 45 % durante los últimos 1.25 segundos de trayectoria. **Normal** conserva el 60 % durante los últimos 1.1 segundos. **Sin pausa** mantiene la velocidad real. La ayuda se desactiva al confirmar una respuesta compatible y la opción se guarda en el dispositivo.

Antes del despegue, **Corrige** indica que tu elección y el tiro no coinciden. Cambia el gesto, vuelve a deslizar o toca el aviso para seguir la trayectoria. La barra indica el tiempo restante para cambiar de decisión.

En GK vs GK, después de un desvío cercano, toca **Recuperar** o pulsa **Espacio** en los siguientes 1.1 segundos. El portero completa la caída, se levanta más rápido y busca el balón suelto si sigue a menos de cinco metros en tu campo. Mover el joystick cancela la persecución. La posesión depende del contacto con el balón.

Cuando aparezca **ATAJA**, toca el aviso, da un toque al círculo derecho o pulsa **Espacio**. **LISTO** confirma que el portero preparó la atajada. Él calcula cuándo lanzarse y, si sueltas el joystick, puede dar un paso para acercarse. Los tiros fuera de alcance todavía pueden entrar.

Para controlar la dirección, desliza a izquierda o derecha y el portero ajustará la altura si aciertas el lado. También puedes elegir una diagonal o usar la cuadrícula de teclas.

### Lances y recuperación

La dirección y la altura seleccionan el estilo para ambos porteros. La barra inferior indica cuándo vuelve el control. Los tiempos se cuentan desde el aterrizaje, en segundos de juego.

| Lance | Recuperación |
| --- | ---: |
| Bloqueo frontal | 0.44 s |
| Rasante | 0.70 s |
| Lateral | 0.83 s |
| Vuelo alto | 1.05 s |

Si hay blocaje, el portero protege el balón contra el pecho. Tras un desvío lateral se apoya con una mano para incorporarse.

### Controles táctiles (navegador móvil)

- Gira el teléfono a horizontal para tener más espacio de juego.
- Desliza un dedo hacia arriba o abajo en la franja central de la cancha para elevar o bajar la cámara. El indicador muestra el ajuste respecto al ángulo original. El gesto funciona en las tres vistas y conserva el zoom.
- Si atrapas el balón durante una estirada, espera a que el portero lo asegure y se incorpore antes de cargar el despeje.
- Arrastra el joystick inferior izquierdo para moverte. Cuanto más lo alejes del centro, más rápido correrás. Puedes cargar el tiro con el otro pulgar.
- Elige el golpeo y desliza desde el círculo derecho o la zona libre entre el centro y los botones de golpeo. La dirección marca el lado y la altura. La potencia depende de la distancia del gesto o del tiempo de carga. Suelta para tirar. También puedes elegir **APUNTA** y mantener el botón sin arrastrar.
- En defensa, desliza en esa misma zona hacia donde quieras lanzarte, incluidas las diagonales. Un toque corto acepta la sugerencia de **ATAJA**. Si anticipas el gesto un poco, el portero espera el momento de la estirada.
- Los botones superiores cambian entre práctica y GK vs GK.
- Toca **VISTA: DETRÁS / LADO: CANCHA / LADO: SEGUIR** en la parte superior para recorrer las tres cámaras.
- Toca **−** o **+** junto al porcentaje para ajustar el zoom.
- El control de movimiento también sigue las direcciones de la pantalla en la cámara lateral.

## Arquitectura

- `MotionKeeperGame.cs`: sesión, entradas, posesión, recogida, lanzamiento balístico, marcador, rival inicial, cámara y HUD lateral.
- `KeeperRig.cs`: portero con modelo zombi CC0 de Quaternius, locomoción acelerada, orientación real, pasos con posiciones de contacto, IK de dos huesos, brazos, lances y poses de golpeo. Si falta el FBX, se muestra el personaje provisional de primitivas.
- `PitchBuilder.cs`: cancha métrica, portería, colisiones, iluminación y Rigidbody del balón.
- `MotionKeeperSetup.cs`: prepara escena y compilación WebGL.

## Compilación y publicación

En Unity, selecciona **Motion Keeper > Compilar para navegador (WebGL)**. El resultado queda en `unity/Builds/WebGL/`. GitHub Actions compila con Unity 6000.0.67f1, prueba el juego en Chrome y, al solicitar la publicación, copia el juego a `/3d/` y el acceso directo a la raíz. La carpeta `reference/` queda fuera del sitio.

El modelo de Quaternius tiene licencia CC0. Puedes consultar su procedencia en `Assets/Resources/QuaterniusZombie/`.

### Desplazamiento defensivo

Con el balón delante, los dos porteros mantienen el pecho orientado hacia la jugada. Usa el joystick con suavidad para ajustar la posición o mantenlo hacia un lado para cubrir más distancia con pasos cruzados. Al invertir la dirección, el portero carga el peso sobre el pie exterior. Al retroceder mantiene la guardia. Antes del disparo hace un salto corto de preparación que no bloquea el movimiento ni el lance.

La compilación de integración continua comprueba el desplazamiento en ambos sentidos de la cancha, la inversión de marcha, los apoyos del salto y la posición de agarre con el modelo de Unity.

### Ocho técnicas de atajada

Con el aviso de atajada, toca el círculo derecho o pulsa Espacio para seguir el tiro. Desliza hacia un lado para elegir la dirección y deja que el portero ajuste la altura. Una diagonal permite elegir también la altura. El portero rival aplica las mismas técnicas al defender su arco.

| Situación | Respuesta |
|---|---|
| Raso cercano | Derrumbe lateral con las piernas recogidas |
| Raso alejado | Estirada rasante con deslizamiento |
| Media altura a un lado | Vuelo lateral |
| Tiro exigente en altura o distancia | Palomita con el brazo del lado del tiro extendido |
| Escuadra | Mano cambiada con el guante superior para desviar |
| Remate frontal o mano a mano | Bloqueo en cruz |
| Raso rápido a distancia de pierna | Parada con el pie y rebote |
| Alto sobre el portero | Salto vertical con ambas manos |

La selección combina el punto de paso previsto, la velocidad y el tiempo de vuelo. Una pelota frontal controlable se puede blocar de pie. Los tiempos de recuperación dependen de la técnica.
