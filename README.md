# Ondas EM

Simulador de reflexión y transmisión de ondas electromagnéticas en la interfaz entre dos medios.

## Abrir en el navegador

Abre `docs/index.html` para usar la versión web local. Funciona en navegadores modernos de ordenador y móvil, con los mismos experimentos, gráficas y fórmulas de la versión Windows.

## Publicar en GitHub Pages

1. Crea un repositorio en GitHub. Para publicar con GitHub Free, elige **Public**.
2. Sube la carpeta `docs` a la raíz del repositorio en la rama `main`. Para publicar solo el simulador basta con esa carpeta.
3. En **Settings → Pages**, selecciona **Deploy from a branch**, la rama **main** y la carpeta **/docs**. Pulsa **Save**.
4. Cuando termine el despliegue, comparte la dirección que aparece en **Settings → Pages**. Para un repositorio llamado `ondas-em`, tendrá el formato `https://TU-USUARIO.github.io/ondas-em/`.

La versión web se sirve como archivos estáticos y no necesita servidor propio, dependencias ni compilación. [Documentación de GitHub Pages](https://docs.github.com/en/pages/getting-started-with-github-pages/configuring-a-publishing-source-for-your-github-pages-site#publishing-from-a-branch)

## Abrir en Windows

- **Instalar.** Comparte `dist/Instalar-OndasEM.msi`, ábrelo y pulsa **Instalar**. Luego busca **Ondas EM** en el menú Inicio. Se puede desinstalar desde **Aplicaciones instaladas**.
- **Usar la versión portable.** Abre `dist/OndasEM.exe` directamente.

Funciona sin conexión en Windows 10 y 11 y usa .NET Framework, que viene incluido en esas versiones de Windows.

## Experimentos

- **Aire → vidrio.** Pon el ángulo en 0°. Verás 4 % de potencia reflejada y 96 % transmitida.
- **Aire → agua, acrílico o diamante.** Compara los porcentajes a 0°. El agua refleja alrededor de 2 % y el diamante alrededor de 17 %.
- **Reflexión total.** Elige el ejemplo vidrio → aire. Baja el ángulo por debajo de 41,81° para recuperar la transmisión.
- **Diamante → aire.** Compara el ángulo crítico con el del vidrio. En el diamante, el umbral está alrededor de 24,4°.
- **Brewster.** Elige el ejemplo correspondiente y cambia la polarización de **p · TM** a **s · TE** para ver cómo cambia la reflexión.
- **Espejo ideal.** Selecciónalo en **Experimento** o activa la casilla. Al cambiar el ángulo, el rayo reflejado cambia de dirección y la potencia reflejada sigue en 100 %. El modelo representa un conductor perfecto. [Electromagnetismo en MIT OpenCourseWare](https://ocw.mit.edu/courses/6-013-electromagnetics-and-applications-spring-2009/resources/mit6_013s09_chap09/)

Puedes escribir los índices y el ángulo, usar el deslizador o elegir el ángulo con un clic en la gráfica. El modelo aplica la ley de Snell y las ecuaciones de Fresnel a medios dieléctricos sin absorción y con permeabilidad magnética relativa igual a 1. Los porcentajes corresponden a potencia. [Referencia de óptica de TU Delft](https://interactivetextbooks.tudelft.nl/tn2421/content/Chap1_Basics/Basics_2022_01Clean.html)

Pulsa **Ver fórmulas** para abrir el cálculo junto a la simulación. Arrastra el separador para ajustar el ancho o pulsa la flecha del panel para cambiarlo de lado. Cambia el ángulo o la polarización para ver cómo se sustituyen los valores. En el ejemplo aire → vidrio con incidencia a 30°, Snell da un ángulo transmitido de aproximadamente 19,47°.

## Compilar

Ejecuta `Compilar.ps1` en Windows PowerShell para generar el ejecutable y el instalador en `dist`. El script usa herramientas incluidas en Windows.

Para publicar una actualización mayor del MSI, cambia `$version` y asigna un nuevo `$productCode` en el script. Conserva `$upgradeCode` para que el instalador detecte las versiones anteriores.
