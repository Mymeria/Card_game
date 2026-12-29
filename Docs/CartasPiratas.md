# Crear cartas piratas

En la ventana Project de Unity, abre `Assets/BG Games/Card Game Core/Source/Content/Cards/Piratas`. Puedes duplicar una carta con Ctrl+D o usar **Create → Piratas**. Al duplicar, cambia también el nombre del Inspector, que es el que verá el jugador.

1. Elige **Maná normal**, **Maná arriesgado** o **Ataque**.
2. Escribe el nombre y la descripción, asigna un Sprite y define el coste. Actualiza la descripción cuando cambies los números. Si el nombre está vacío se usa el del archivo.
3. Edita el efecto. Una fuente normal genera una cantidad fija. Una arriesgada tira el dado indicado, suma el modificador y limita el total entre el mínimo y el máximo. Para utilizar todo el intervalo de un D20 cambia también el máximo a 20.
4. En un ataque, **Héroe rival** inflige el daño automáticamente. **Unidad enemiga** y **Cualquier enemigo** abren la selección de objetivo. El botón derecho cancela y devuelve carta y maná.
5. Deja el héroe vacío para permitir cualquier mazo y el precio en 0 para disponer de la carta sin comprarla. Las cartas usan el marco neutral. El sonido es opcional. La animación acepta un prefab con Animator que se reproduce al resolver el efecto y se retira tras tres segundos.
6. Pulsa **Añadir a la colección** una vez por carta nueva. El botón registra el GUID y las etiquetas de Addressables. No hace falta crear una fábrica de lógica adicional. Guarda el proyecto y vuelve a abrir la escena Deck para recargar la colección.

## Probar una partida

En Deck, crea un mazo con dos copias de cada uno de los cinco ejemplos. Guárdalo y selecciónalo desde Menu. Para enfrentarte a las nuevas cartas selecciona **Piratas** como mazo de IA. Es un mazo mixto con unidades del paquete.

Con al menos una carta pirata el mazo usa maná de fuentes en lugar del incremento de energía clásico. Esta decisión se aplica por separado a cada jugador. Incluye fuentes de coste cero y procura conservar alguna en la mano inicial.

Arrastra las fuentes hacia tu lado. Se registran en una zona lateral permanente, sin ocupar huecos de unidad. Cada copia genera desde el siguiente turno propio. El maná sin usar se pierde al regenerar. Cada fuente arriesgada hace su propia tirada automática. Los ataques se consumen al resolverse.

Los valores de los ejemplos son provisionales. El texto de las cartas piratas se edita directamente en español y no se traduce automáticamente.
