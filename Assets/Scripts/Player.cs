using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class Player : MonoBehaviour
{
    Rigidbody rb;
    const float speed = 7f;
    const float jumpForce = 7f;
    const float sentonForce = 14f;

    public float distanciaRayo;
    int jugadorLayer;
    private LayerMask capaSuelo;
    public Vector3 direction;
    private Vector2 movementInput = Vector2.zero;

    public bool quieto;
    public bool bloqueando;
    public bool agarrando;
    public bool cayendo;

    // Variables de Puñetazo (ajusta estos valores)
    private const float MAX_CHARGE_TIME = 1.0f; // 1 segundo para la carga máxima
    private const float MIN_PUNCH_DISTANCE = 1f; // Distancia para 0s de carga
    private const float MAX_PUNCH_DISTANCE = 5f; // Distancia para 1s de carga (MAX_CHARGE_TIME)

    // Variables de estado
    private bool isPunchButtonHeld = false;
    private float punchStartTime = 0f; // Usaremos el tiempo de inicio en lugar de un acumulador
    

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        distanciaRayo = transform.localScale.y + 0.1f;
        jugadorLayer = LayerMask.GetMask("Player");
        capaSuelo = ~jugadorLayer;
    }

    void Update()
    {
        float X = movementInput.x;
        float Z = movementInput.y;

        if(X == 0 && Z == 0){
            quieto = true;
        }else{
            quieto = false;
            direction = new Vector3(X, 0, Z);
        }

        if (direction.magnitude > 1f) direction.Normalize();

    }

    void FixedUpdate(){
        if (quieto || cayendo){
            if(isOnGround()){
                rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
            }
            return;
        }

        rb.linearVelocity = new Vector3(direction.x * speed, rb.linearVelocity.y, direction.z * speed);
        girarSprite(direction.x, direction.z);
    }

    bool isOnGround(){
        Vector3 origen = transform.position;
        Vector3 direccion = Vector3.down;

        if (Physics.Raycast(origen, direccion, distanciaRayo, capaSuelo)){
            cayendo = false;
            return true;
        }else{
            return false;
        }
    }

    void girarSprite(float X, float Z){
        Vector3 input = obtenerDireccionObjetivo(X,Z);
        if (input == Vector3.zero) return;

        float velocidadRotacion = 540f;
        float angulo = Mathf.Atan2(input.x, input.z) * Mathf.Rad2Deg;

        Quaternion rotacionObjetivo = Quaternion.Euler(0, angulo, 0);

        // 🔹 Interpola suavemente hacia esa rotación
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            rotacionObjetivo,
            velocidadRotacion * Time.deltaTime
        );
        float rotacionActual = transform.eulerAngles.y;
    }

    Vector3 obtenerDireccionObjetivo(float X, float Z){
        return new Vector3(X, 0, Z).normalized;
    }

    //--------------------------- MECANICAS ------------------------------

    public void OnMove(InputValue value){
        movementInput = value.Get<Vector2>();
    }

    public void OnJump(InputValue value){
        if(!value.isPressed || !isOnGround()) return;

        Debug.Log("Salto");
        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
    }

    public void OnPuñetazo(InputValue value){
        if (value.isPressed && !isPunchButtonHeld)
        {
            isPunchButtonHeld = true;
            // Almacena el tiempo exacto en el que el botón fue presionado
            punchStartTime = Time.time; 
            Debug.Log("Cargando puñetazo...");
        }

        if (!value.isPressed && isPunchButtonHeld)
        {
            isPunchButtonHeld = false;
            
            // 1. Calcular el tiempo total de carga
            float chargeDuration = Time.time - punchStartTime;

            // 2. Limitar el tiempo de carga al máximo definido
            float clampedChargeTime = Mathf.Min(chargeDuration, MAX_CHARGE_TIME);

            // 3. Calcular la potencia (0.0 a 1.0)
            float chargeRatio = clampedChargeTime / MAX_CHARGE_TIME;

            // 4. Calcular la distancia del puñetazo usando la potencia
            float distanciaPuñetazo = Mathf.Lerp(MIN_PUNCH_DISTANCE, MAX_PUNCH_DISTANCE, chargeRatio);

            // --- Lógica de Movimiento ---
            float rotacionY = transform.eulerAngles.y;
            Vector3 dir = Quaternion.Euler(0, rotacionY, 0) * Vector3.forward;

            Vector3 nuevaPos = rb.position + dir * distanciaPuñetazo;

            rb.MovePosition(nuevaPos);

            Debug.Log($"Carga: {clampedChargeTime:F2}s. Distancia: {distanciaPuñetazo:F2}m.");

            //Golpear a otro
            //Aturdir
        }
    }

    public void OnBloquear(InputValue value){
        bloqueando = value.isPressed;
        if(bloqueando) Debug.Log("Bloqueando");
    }

    public void OnAgarrar(InputValue value){
        agarrando = value.isPressed;
        if(agarrando) Debug.Log("Agarrando");
    
        //Disparar raycast para comprobar si hay un jugador
        // Si hay un jugador, agarralo
    }

    public void OnSenton(InputValue value){
        if(!value.isPressed || isOnGround()) return;

        rb.AddForce(Vector3.down * sentonForce, ForceMode.Impulse);
        cayendo = true;
        rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);

        Debug.Log("Senton");
    }

    public void OnPuñetazoGancho(InputValue value){
        if(!value.isPressed || !isOnGround()) return;

        Debug.Log("Puñetazo Gancho");

        float rotacionY = transform.eulerAngles.y;
        Vector3 dir = Quaternion.Euler(0, rotacionY, 0) * Vector3.forward;

        float distanciaPuñetazo = 0.5f; // distancia fija a avanzar (variable)
        Vector3 nuevaPos = rb.position + dir * distanciaPuñetazo;

        rb.MovePosition(nuevaPos);

        //Disparar raycast para comprobar si hay un jugador delante
        // Si hay un jugador, stunealo
        // Si el jugador tiene el escudo, bonus de stun

    }



    //--------------------------------------------------------------------

    //Este metodo lo llama el jugador que stunea a otro.
    //La duración de stun la calcula el que stunea, antes de llamar a la función, dependiendo de sus boosts.
    //Al mismo tiempo, el que recibe el stun reduce la duración con sus boosts.
    public IEnumerator Stunear(float duracion){
        //Desactivar controles
        //Animación de stun
        //Esperar duracion
        //Activar controles
        yield return null;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawLine(transform.position, transform.position + Vector3.down * distanciaRayo);
    }
}
