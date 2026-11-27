# PlantCare - .NET MAUI (Android)

## Requisitos
- Visual Studio 2022 actualizado con la carga de trabajo **Desarrollo de la interfaz de usuario de aplicaciones multiplataforma .NET (.NET MAUI)**.
- SDK de .NET 10 y Android SDK/emulador o un teléfono Android.
- Una API Key de Pl@ntNet para identificar plantas.
- Opcional: una API Key de Perenual para intentar obtener datos de cuidados.

## Abrir
1. Descomprime la carpeta.
2. Abre `PlantCare.csproj` desde Visual Studio.
3. Espera a que termine la restauración.
4. Selecciona un emulador Android o conecta tu teléfono y ejecuta.

## API Keys
1. Regístrate en https://my.plantnet.org/ y consigue tu clave de Pl@ntNet.
2. Abre la app, entra en **Ajustes** y guarda la clave. La identificación necesita esta clave.
3. Opcional: consigue una clave en https://perenual.com/docs/api y guárdala también desde **Ajustes** para consultar cuidados.
4. Las claves se guardan con `SecureStorage` en el dispositivo. Para distribuir la app, protege las llamadas mediante un backend y no incluyas claves privadas en el cliente.

## Qué incluye
- Inicio, Identificar, Resultado, **Explorar**, Detalle de especie, Mis plantas y Ajustes (todas navegables).
- **Explorador de plantas** con la API pública de iNaturalist (gratis, sin llave):
  - Lista de especies (nombre común, nombre científico, foto y número de observaciones), 30 por página.
  - Paginación infinita al llegar al final y buscador por nombre.
  - Pantalla de detalle con familia, género, orden, rango, observaciones, estado de conservación y descripción.
  - Indicador de carga y mensaje de error con botón **Reintentar** cuando no hay internet (probar en modo avión).
  - Las peticiones son asíncronas (`HttpClient` + `System.Text.Json`), no bloquean la interfaz.
- Permiso de cámara pedido en tiempo de ejecución con explicación previa; si se niega, la app sigue funcionando y ofrece abrir los ajustes.
- Sin clave de Pl@ntNet, Identificar muestra un resultado de prueba para poder recorrer todas las pantallas.
- Cámara y galería mediante `MediaPicker`.
- Identificación con Pl@ntNet.
- Consulta opcional de cuidados con Perenual.
- Colección local en un archivo JSON dentro del almacenamiento privado de la app.
- Preferencias locales con `Preferences`.

## Importante
- La identificación es una sugerencia probabilística, no un diagnóstico definitivo.
- Los textos de cuidados de respaldo son generales. Confirma las necesidades de la especie antes de actuar.
- Perenual puede limitar funciones según el plan y los permisos de la API Key.
- El ejemplo está preparado para Android. Para iOS/Windows agrega los TargetFrameworks y configura los permisos correspondientes.
