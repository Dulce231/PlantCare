# 🌱 PlantCare — .NET MAUI (Android)

Identifica plantas con una foto, explora miles de especies y guarda tu propia colección.

## Pantallas
| Pestaña | Qué hace |
|---|---|
| **Inicio** | Saludo, acceso rápido a identificar, explorar y tu colección, plantas recientes y consejo del día. |
| **Identificar** | Toma o elige una foto y se analiza automáticamente (Pl@ntNet). Muestra el resultado con nivel de coincidencia, cuidados y otras posibilidades. |
| **Explorar** | Lista de especies de iNaturalist con foto, buscador, búsquedas rápidas y carga infinita. Al tocar una planta se abre su detalle (familia, género, orden, observaciones, conservación, descripción). |
| **Mis plantas** | Cuadrícula con las plantas guardadas. Al tocar una se ve su ficha y se puede eliminar. |

## Requisitos
- Visual Studio con la carga de trabajo **.NET MAUI** y SDK de .NET 10.
- Emulador Android o teléfono Android.

## Claves de las APIs (integradas en la app)
El usuario **no** tiene que escribir ninguna clave: van dentro del código, en un archivo privado que **no se sube a GitHub**.

1. Copia `Services/ApiKeys.Local.cs.example` como `Services/ApiKeys.Local.cs`.
2. Pega tu clave de Pl@ntNet (https://my.plantnet.org/) y, opcionalmente, la de Perenual (https://perenual.com/docs/api).
3. Compila y ejecuta.

Sin `ApiKeys.Local.cs` (o con las claves de ejemplo) la app funciona en **modo demostración**: Identificar devuelve un resultado de ejemplo para poder recorrer todas las pantallas. Explorar usa iNaturalist, que es gratuita y no necesita clave.

> Nota: una clave dentro de una app instalada puede extraerse del APK. Para publicar la app en una tienda conviene mover las llamadas a un servidor propio.

## Detalles técnicos
- Peticiones asíncronas con `HttpClient` y conversión de JSON a objetos con `System.Text.Json` (no bloquean la interfaz).
- Indicadores de carga y estados de error con botón **Reintentar**; la app no se cierra sin internet (probado con modo avión).
- Permiso de cámara pedido en tiempo de ejecución con explicación previa. Si se niega, la app sigue funcionando, ofrece la galería y abrir los ajustes.
- Colección guardada en un archivo JSON privado de la app.

## Importante
La identificación es una sugerencia probabilística. Confirma las necesidades de cada especie antes de actuar.
