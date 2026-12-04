corrige todos # 🌱 PlantCare — .NET MAUI (Android)

PlantCare ayuda a conocer plantas mediante una foto, explorar especies y guardar una colección personal. Es un proyecto educativo para Android; sus identificaciones son orientativas y no sustituyen la asesoría de un especialista.

## Tecnologías

- C#, .NET 10 y .NET MAUI para la interfaz y la navegación.
- iNaturalist para explorar especies sin llave; Pl@ntNet para identificación y Perenual, opcionalmente, para cuidados.
- `HttpClient` y `System.Text.Json` para consultas y conversión de datos; almacenamiento local en JSON para la colección.
- MAUI Essentials para cámara, galería, permisos y estado de conectividad.

## Pantallas
| Pestaña | Qué hace |
|---|---|
| **Inicio** | Saludo, acceso rápido a identificar, explorar y tu colección, plantas recientes y consejo del día. |
| **Identificar** | Toma o elige una foto y se analiza automáticamente (Pl@ntNet). Muestra el resultado con nivel de coincidencia, cuidados y otras posibilidades. |
| **Explorar** | Lista de especies de iNaturalist con foto, buscador, búsquedas rápidas y carga infinita. Al tocar una planta se abre su detalle (familia, observaciones, conservación, tipo, nombre en inglés y descripción). |
| **Mis plantas** | Cuadrícula con las plantas guardadas. Al tocar una se ve su ficha y se puede eliminar. |

## Capturas de pantalla

Para agregar tus imágenes, crea la carpeta `docs/capturas` en el repositorio y guarda cada captura con el nombre indicado. Después, en este archivo, elimina `<!--` y `-->` de la línea correspondiente para que se muestre la imagen. Si usas otro nombre o formato, actualiza también la ruta.

### Inicio

Archivo: `docs/capturas/inicio.png`

<!-- ![Pantalla de inicio de PlantCare](docs/capturas/inicio.png) -->

### Identificar planta

Archivo: `docs/capturas/identificar.png`

<!-- ![Pantalla para identificar una planta](docs/capturas/identificar.png) -->

### Resultado de identificación

Archivo: `docs/capturas/galeria.png`

<!-- ![Pantalla para identificar una planta](docs/capturas/galeria.png) -->

Archivo: `docs/capturas/camara.png`

<!-- ![Pantalla para identificar una planta](docs/capturas/camara.png) -->

Archivo: `docs/capturas/resultado.png`

<!-- ![Resultado de la identificación de una planta](docs/capturas/resultado.png) -->

### Explorar especies

Archivo: `docs/capturas/explorar.png`

<!-- ![Pantalla para explorar especies](docs/capturas/explorar.png) -->

### Detalle de una especie

Archivo: `docs/capturas/detalle-especie.png`

<!-- ![Detalle de una especie](docs/capturas/detalle-especie.png) -->

### Mis plantas

Archivo: `docs/capturas/mis-plantas.png`

<!-- ![Colección de plantas guardadas](docs/capturas/mis-plantas.png) -->

### Detalle de una planta guardada


## Video de demostración

[Ver video de demostración](docs/PlantCare.mp4)

## Ejecutar

1. Instala Visual Studio con la carga de trabajo **Desarrollo de .NET MAUI**, el SDK de .NET 10 y el SDK de Android.
2. Clona el repositorio y abre `PlantCare.slnx` en Visual Studio.
3. Selecciona un emulador Android o conecta un teléfono con depuración USB y ejecuta el proyecto **PlantCare**. Requiere Android 6.0 (API 23) o superior.
4. Para identificación real configura las claves como se indica abajo. Sin ellas puedes recorrer la aplicación en modo demostración.

Las versiones compartidas se publican en [Releases](https://github.com/Dulce231/PlantCare/releases). Descarga el APK, ábrelo en Android y, si el sistema lo solicita, autoriza la instalación desde esa fuente. Un APK de depuración es solo para pruebas y no está destinado a una tienda.

## Claves de las APIs (integradas en la app)
El usuario **no** tiene que escribir ninguna clave: van dentro del código, en un archivo privado que **no se sube a GitHub**.

1. Copia `Services/ApiKeys.Local.cs.example` como `Services/ApiKeys.Local.cs`.
2. Pega tu clave de Pl@ntNet (https://my.plantnet.org/) y, opcionalmente, la de Perenual (https://perenual.com/docs/api).
3. Compila y ejecuta.

Sin `ApiKeys.Local.cs` (o con las claves de ejemplo) la app funciona en **modo demostración**: Identificar devuelve un resultado de ejemplo para poder recorrer todas las pantallas. Explorar usa iNaturalist, que es gratuita y no necesita clave.

> Importante: una clave dentro de una app instalada puede extraerse del APK aunque el archivo local no se suba a GitHub. No compartas un APK compilado con claves privadas. Para una versión pública, mueve las llamadas autenticadas a un servidor propio.

### Crear un APK de demostración sin claves locales

En PowerShell, desde la raíz del proyecto, ejecuta:

```powershell
dotnet build PlantCare.csproj -c Debug -f net10.0-android -t:SignAndroidPackage -p:ExcludeLocalApiKeys=true -p:AndroidPackageFormat=apk -p:AndroidUseSharedRuntime=false -p:EmbedAssembliesIntoApk=true
```

El APK firmado con la clave de depuración se genera en `bin\Debug\net10.0-android`. Esta opción excluye `Services\ApiKeys.Local.cs`: Identificar funciona en modo demostración y Explorar sigue consultando iNaturalist. Verifica el APK en un dispositivo limpio antes de subirlo a Releases.

## Detalles técnicos
- Peticiones asíncronas con `HttpClient` y conversión de JSON a objetos con `System.Text.Json` (no bloquean la interfaz).
- Indicadores de carga y estados de error con botón **Reintentar** cuando no se pueden consultar los datos.
- Permiso de cámara pedido en tiempo de ejecución con explicación previa. Si se niega, la app sigue funcionando, ofrece la galería y abrir los ajustes.
- Colección guardada en un archivo JSON privado de la app.

## Práctica y evidencia en Android

La práctica del explorador y la opción de cámara de la sesión 7 están integradas en PlantCare. Para grabar el video:

1. Con internet, abre **Explorar**: muestra el indicador de carga y la primera página de hasta 30 especies. Desplázate para mostrar al menos 20; prueba también el buscador o la carga de más resultados.
2. Toca una planta y muestra su detalle: nombre, familia, avistamientos, estado de conservación y tipo. Algunos datos dependen de la información disponible en iNaturalist.
3. Vuelve a **Explorar**, activa el modo avión y desactiva también Wi-Fi si permanece encendido. Realiza una búsqueda nueva: debe aparecer un mensaje de error con **Reintentar**, sin cerrarse la aplicación. Desactiva el modo avión, recupera internet y pulsa **Reintentar**.
4. Abre **Identificar** y pulsa **Tomar foto**. Muestra la explicación y la solicitud de permiso; prueba concederlo, tomar una foto y verla en pantalla. Para probar la negativa, restablece antes el permiso de cámara en los ajustes de Android, niégalo y comprueba que puedes seguir usando la aplicación o elegir una imagen de la galería.
5. Recorre las pestañas **Inicio**, **Identificar**, **Explorar** y **Mis plantas** para mostrar la navegación del proyecto final.

La identificación real requiere configurar una clave de Pl@ntNet; sin ella se usa el resultado de demostración. La foto se conserva en el teléfono y, cuando se utiliza Pl@ntNet, se envía al servicio para identificarla.

## Revisión antes de entregar

- [ ] Instalar el APK en un dispositivo o emulador limpio y abrirlo.
- [ ] Probar sin internet y recuperar la conexión con **Reintentar**.
- [ ] Guardar una planta, cerrar la app y comprobar que permanece al abrirla de nuevo.
- [ ] Conceder y negar el permiso de cámara; probar la galería.
- [ ] Verificar el nombre e ícono de PlantCare en el dispositivo.
- [ ] Añadir las capturas, enlazar el video y subir el APK probado a Releases.

## Guion de presentación

En 3 a 5 minutos: explica el problema de conocer y organizar plantas; muestra las pantallas, una foto y la colección; describe cómo se consultan y convierten los datos de las APIs sin bloquear la interfaz y cómo se gestionan errores y permisos; concluye con mejoras como mover las claves a un servidor y ampliar la información de cuidados.

## Importante
La identificación es una sugerencia probabilística. Confirma las necesidades de cada especie antes de actuar.
