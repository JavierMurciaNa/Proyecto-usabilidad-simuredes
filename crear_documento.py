from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
out = r'D:\Camilo\Laboratorio_Virtual_RC-main (1)\Laboratorio_Virtual_RC-main V3\Documentacion_Telnet_y_terminal.docx'
doc=Document(); sec=doc.sections[0]
sec.top_margin=Inches(.68); sec.bottom_margin=Inches(.68); sec.left_margin=Inches(.78); sec.right_margin=Inches(.78)
styles=doc.styles; styles['Normal'].font.name='Aptos'; styles['Normal'].font.size=Pt(10); styles['Normal'].font.color.rgb=RGBColor(42,52,65)
for st,sz,col in [('Title',25,'12304A'),('Heading 1',16,'12304A'),('Heading 2',12,'087E8B')]:
 s=styles[st]; s.font.name='Aptos Display'; s.font.size=Pt(sz); s.font.bold=True; s.font.color.rgb=RGBColor.from_string(col)
def H(t,l=1): doc.add_heading(t,level=l)
def P(t): doc.add_paragraph(t)
def B(t): doc.add_paragraph(t,style='List Bullet')
def code(t):
 p=doc.add_paragraph(); p.paragraph_format.left_indent=Inches(.12); p.paragraph_format.space_before=Pt(3); p.paragraph_format.space_after=Pt(8)
 r=p.add_run(t); r.font.name='Consolas'; r.font.size=Pt(8); r.font.color.rgb=RGBColor(25,52,72)

doc.add_paragraph('Configuración y funcionamiento del terminal Telnet',style='Title')
p=doc.add_paragraph(); r=p.add_run('Laboratorio Virtual RC'); r.bold=True; r.font.color.rgb=RGBColor(8,126,139)
P('Este documento explica cómo se integra la conexión Telnet con la escena de Unity: qué componente carga la configuración, cómo se selecciona un equipo, cómo viajan los comandos y las respuestas, y dónde quedan los datos guardados. La aplicación funciona como cliente: inicia una conexión TCP hacia un equipo remoto que debe tener un servicio Telnet escuchando en la IP y puerto seleccionados.')

H('1. Componentes que participan')
P('La funcionalidad está distribuida en varios scripts y objetos de interfaz. No hay un único módulo que haga todo; los componentes se comunican mediante referencias asignadas en el Inspector y eventos de Unity.')
for x in ['ConfigManager y AppConfig: mantienen la configuración global de red durante la ejecución. ConfigManager es un singleton persistente entre escenas y carga el JSON al iniciar.', 'TelnetClient: abre y mantiene el socket TCP, transmite texto, recibe bytes del equipo remoto y publica eventos de conexión y datos.', 'TelnetUI: conecta los eventos del cliente con el panel visual. Prepara el texto recibido, lo presenta y reenvía los comandos escritos.', 'Campo de entrada y controles del teclado virtual: capturan texto y lo entregan a TelnetUI para su envío.', 'TerminalToggle: controla si el Canvas del terminal está visible. Ocultar el Canvas solo afecta a la presentación; no es el mecanismo que cierra el socket.', 'InitialTestManager y WireTestManager: guardan localmente resultados de tiempo de ejercicios en un archivo de texto.']:
 B(x)

H('2. Cómo se configura la IP y los puertos')
H('2.1 Carga de la configuración',2)
P('Al iniciar, ConfigManager busca config.json en Application.persistentDataPath. Si lo encuentra, lee el texto JSON y lo convierte al objeto AppConfig, que contiene ip y cuatro enteros de puerto (puerto1 a puerto4). Al ser un singleton, otras escenas pueden consultar ConfigManager.Instance.Config sin volver a cargar el archivo.')
code('{\n  "ip": "192.168.1.50",\n  "puerto1": 8080,\n  "puerto2": 8081,\n  "puerto3": 8082,\n  "puerto4": 8083\n}')
P('El ejemplo ilustra la forma de los campos esperados; los números son valores de muestra, no valores universales. Si el archivo no existe, el código usa 127.0.0.1, puerto1 8080, puerto2 8081 y puerto3 8082. puerto4 no recibe un valor en el bloque de valores predeterminados, por lo que queda en cero hasta que una configuración válida lo asigne.')
H('2.2 Aplicación del host y selección del puerto',2)
P('TelnetClient tiene valores iniciales declarados en el componente (host 127.0.0.1 y port 5000). En Start reemplaza el host con ConfigManager.Instance.Config.ip, registra el evento de cambio del desplegable y empieza el ciclo de conexión. El puerto se cambia cuando se procesa una selección del desplegable: Router-1 se asocia a puerto1, PC1 a puerto2, PC2 a puerto3 y PC3 a puerto4.')
P('Esto implica que el puerto inicial 5000 del Inspector y los puertos de fallback 8080–8082 son fuentes diferentes. El puerto que se use depende del valor del componente y de si se produce una selección del dropdown que llame a OnPortChanged. Al integrar o desplegar el proyecto, se deben revisar en la escena el valor inicial, las opciones exactas del dropdown y la configuración JSON para confirmar el destino efectivo.')
H('2.3 Requisitos de red',2)
P('La IP identifica el equipo destino desde el punto de vista de la máquina que ejecuta la aplicación. El puerto identifica el servicio Telnet dentro de ese equipo. El servicio remoto debe estar activo, aceptar conexiones TCP en ese puerto y ser alcanzable por la red local o ruta configurada. Un puerto que solo esté abierto en localhost no será accesible desde otro dispositivo; en ese caso debe configurarse la dirección de red del equipo servidor.')

H('3. Arranque, conexión y reconexión')
P('Cuando TelnetClient.Start se ejecuta, escucha cambios del puerto, toma la IP configurada e invoca Connect. Connect crea un hilo de fondo que ejecuta ConnectionLoop; así, la espera de red y la lectura no bloquean el hilo de renderizado de Unity. El intento de conexión tiene un límite de cinco segundos. Si lo supera, coloca un mensaje de fallo en la cola para la interfaz.')
P('Cuando el socket conecta, TelnetClient obtiene el NetworkStream, encola el mensaje de conectado y programa el evento OnConnected. Después revisa periódicamente si hay datos disponibles, los lee en bloques de hasta 4096 bytes y los convierte desde ASCII. Cada bloque se encola para que Update lo entregue a OnDataReceived en el hilo principal, donde Unity puede actualizar con seguridad la interfaz.')
P('Si el equipo cierra la conexión, ocurre un error o se cambia de destino y se cierra el socket, el bloque finally limpia el stream y el cliente, y encola OnDisconnected. Con autoReconnect activo (por defecto) ConnectionLoop espera reconnectDelay, que vale tres segundos, y vuelve a intentar conectar mientras running siga activo. Al cerrar la aplicación, OnApplicationQuit detiene el ciclo, espera brevemente al hilo y cierra los recursos de red.')
P('La conexión/desconexión de red se distingue de mostrar/ocultar el panel: TerminalToggle alterna la visibilidad del Canvas con la tecla T y ofrece métodos para botones. Su código no llama a TelnetClient para desconectar; por tanto, cerrar visualmente el terminal no necesariamente termina la sesión Telnet.')

H('4. Flujo de un comando en el terminal CLI')
for x in ['El usuario escribe en TMP_InputField, directamente con teclado físico o con los botones virtuales.', 'Al pulsar Enter, TelnetUI verifica la tecla y llama a SendCommand. El botón virtual Entrar llama al mismo método. Una entrada vacía se representa como una línea vacía.', 'TelnetUI retira saltos de línea finales y llama a TelnetClient.Send. La capa cliente añade CRLF y convierte la cadena a ASCII.', 'TelnetClient escribe los bytes en NetworkStream. Si no hay un cliente conectado, devuelve el mensaje “No conectado” al panel.', 'El servidor interpreta el comando y devuelve bytes. TelnetClient los pasa por la cola hacia TelnetUI.AppendOutput.', 'TelnetUI elimina secuencias de control ANSI, normaliza saltos de línea y programa la actualización de TMP_Text. La vista se desplaza hacia el final para mostrar la respuesta reciente.']:
 B(x)
P('El texto del terminal se mantiene en buffers en memoria y se limita con maxOutputChars (10 000 por defecto). ClearOutput limpia esos buffers. No se encontró una rutina que guarde automáticamente el historial CLI en un archivo.')

H('5. Teclado virtual e interacción de escritura')
P('La clase KeyboardCLI incluye operaciones básicas para insertar un carácter, borrar el último, insertar un espacio y alternar entre grupos de botones normal/mayúsculas. Para el terminal, TelnetUI.VirtualKeyPress implementa además las acciones Entrar, Retroceso, Espacio, flechas izquierda/derecha y Caps. Caps convierte letras a mayúsculas y los dígitos 1–0 a los símbolos asociados definidos por el script.')
P('El componente TypingArea responde a la entrada y salida de las manos etiquetadas LeftHand y RightHand en el área de escritura; activa o desactiva el modelo de cada mano de escritura. Estas funciones apoyan la interacción VR, mientras que el envío de texto continúa pasando por el campo de entrada y TelnetUI.')

H('6. Datos que se guardan y exportación')
H('Configuración',2)
P('config.json se lee desde la carpeta persistente de la aplicación, pero el código revisado no lo crea ni lo modifica. Para personalizar la IP y los puertos, el archivo debe estar colocado en esa ubicación por el proceso de instalación o por una herramienta externa. La ruta exacta depende de la plataforma; el cliente imprime persistentDataPath en el registro de Unity.')
H('Resultados de prácticas',2)
P('InitialTestManager agrega líneas a tiempos.txt cuando finalizan grupos de tareas. Las líneas incluyen fecha y hora, tipo de grupo (marcadores A-B-C o movimientos M-RX-RY) y duración en segundos. WireTestManager agrega registros con fecha y hora, el rótulo “Ejercicio de cableado” y el tiempo empleado. Ambos usan File.AppendAllText, de modo que conservan las entradas previas agregando nuevas líneas al final.')
H('Exportación',2)
P('En los scripts revisados no aparece una acción de interfaz para exportar datos ni una generación de CSV, Excel o PDF. El archivo tiempos.txt es un registro local de texto que puede localizarse mediante persistentDataPath y copiarse usando un mecanismo externo, pero eso no equivale a una función de exportación integrada en el programa. La salida CLI tampoco se exporta automáticamente.')

H('7. Privacidad y seguridad de la comunicación')
P('La aplicación envía los comandos como bytes ASCII sobre TCP y recibe la salida del equipo. En TelnetClient no se observa cifrado TLS ni un protocolo SSH, y tampoco se ve una gestión de credenciales propia. Telnet convencional transmite datos sin cifrado; por ello, el contenido podría ser visible para otros participantes de una red no confiable. No se deben introducir contraseñas ni datos sensibles en redes públicas o compartidas.')
P('En el código inspeccionado, la configuración se lee localmente y los tiempos se escriben localmente; no se encontró que estos archivos se envíen a un servicio externo. Esta conclusión cubre los scripts citados, no necesariamente plugins, SDKs, servicios de telemetría o componentes fuera de ese alcance. La aplicación registra la ruta persistente y algunos mensajes de conexión en el log de Unity.')

H('8. Diagrama de secuencia de conexión Telnet')
P('El usuario selecciona el destino, el cliente abre el canal TCP, y luego los comandos y respuestas atraviesan las capas mostradas. El panel visualiza eventos, pero el socket pertenece a TelnetClient.')
code('Usuario      Dropdown/CLI      TelnetUI       TelnetClient      Equipo remoto\n  |                |                |                |                 |\n  |-- seleccionar destino ---------->|                |                 |\n  |                |-- cambio puerto ---------------->|                 |\n  |                |                |                |-- TCP connect -->|\n  |                |                |                |<-- conexión -----|\n  |                |                |<-- OnConnected-|                 |\n  |-- escribir comando ------------>|                |                 |\n  |                |                |-- Send(texto)->|                 |\n  |                |                |                |-- ASCII+CRLF --->|\n  |                |                |                |<-- bytes respuesta|\n  |                |                |<-- OnDataReceived                |\n  |                |<-- texto limpiado                |                 |\n  |                |                |                |                 |\n  |-- cambiar destino/cerrar ------>|                |-- cerrar TCP -->|\n  |                |                |<-- desconexión-|                 |\n  |                |                |                |-- reintento* --->|\n\n* Reintento cada 3 s mientras autoReconnect esté activo.')

H('9. Resumen del recorrido integrado')
P('La configuración determina a qué dirección se conecta TelnetClient. El dropdown selecciona el puerto asociado al equipo; el cliente gestiona el socket y los hilos de red; TelnetUI adapta las entradas y salidas para el panel; el teclado virtual alimenta el mismo campo de texto; y los gestores de ejercicios guardan sus tiempos en un archivo local separado. La visibilidad del panel es independiente de la conexión, el historial CLI es temporal y la exportación no está implementada en los scripts revisados.')

for s in doc.sections:
 f=s.footer.paragraphs[0]; f.alignment=WD_ALIGN_PARAGRAPH.RIGHT
 rr=f.add_run('Laboratorio Virtual RC  |  '); rr.font.size=Pt(8); rr.font.color.rgb=RGBColor(110,125,140)
 fld=OxmlElement('w:fldSimple'); fld.set(qn('w:instr'),'PAGE'); f._p.append(fld)
doc.core_properties.title='Configuración y funcionamiento del terminal Telnet'; doc.core_properties.subject='Integración de red, interfaz, persistencia y seguridad'; doc.core_properties.author='Laboratorio Virtual RC'
doc.save(out); print(out)
