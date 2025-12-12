using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class Player : MonoBehaviour
{
    Rigidbody rb;
    const float speed = 7f;
    const float jumpForce = 7f;
    const float sentonForce = 14f;
    const float speedOnAir = 3.5f;
    const float puñetazoGanchoDistance = 0.5f;

    private int jugadorLayer;
    private LayerMask capaSuelo;
    public Vector3 direction = new Vector3 (0,0,0);
    private Vector3 movementInput = Vector3.zero;

    public bool OnGround = false;
    public bool inertia = false;

    // Variables de Puñetazo (ajusta estos valores)
    private const float MAX_CHARGE_TIME = 1.0f; // 1 segundo para la carga máxima
    private const float MIN_PUNCH_DISTANCE = 1f; // Distancia para 0s de carga
    private const float MAX_PUNCH_DISTANCE = 5f; // Distancia para 1s de carga (MAX_CHARGE_TIME)

    // Variables de estado
    private bool isBlocking = false;
    private bool isGrabbing = false;
    private bool isFalling = false;
    private bool isPunching = false;
    private float punchStartTime = 0f; // Usaremos el tiempo de inicio en lugar de un acumulador

    private PlayerInputActions _inputActions;
    private InputAction _moveAction;
    private InputAction _jumpAction;
    private InputAction _puñetazoAction;
    private InputAction _bloquearAction;
    private InputAction _agarrarAction;
    private InputAction _sentonAction;
    private InputAction _puñetazoGanchoAction;

    void Awake()
    {
        _inputActions = new PlayerInputActions(); // Reemplaza con el nombre de tu clase generada

        _jumpAction = _inputActions.Player.Jump;
        _moveAction = _inputActions.Player.Move;
        _puñetazoAction = _inputActions.Player.Puñetazo;
        _bloquearAction = _inputActions.Player.Bloquear;
        _agarrarAction = _inputActions.Player.Agarrar;
        _sentonAction = _inputActions.Player.Senton;
        _puñetazoGanchoAction = _inputActions.Player.PuñetazoGancho;
    }

    void OnEnable()
    {
        _inputActions.Enable();
        // 3. Suscríbete a los eventos deseados
        _jumpAction.performed += HandleJump;
        _jumpAction.canceled += HandleJump;

        _moveAction.performed += HandleMove;
        _moveAction.canceled += HandleMove;

        // Suscripción de Puñetazo
        _puñetazoAction.started += HandlePuñetazo;
        _puñetazoAction.canceled += HandlePuñetazo;
        
        // Suscripción de Bloquear
        _bloquearAction.performed += HandleBloquear;
        _bloquearAction.canceled += HandleBloquear;

        // AGARRAR (Performed para activar, Canceled para desactivar)
        _agarrarAction.performed += HandleAgarrar;
        _agarrarAction.canceled += HandleAgarrar;

        // SENTÓN (Solo Performed para la ejecución instantánea)
        _sentonAction.performed += HandleSenton;
        
        // PUÑETAZO GANCHO (Solo Performed para la ejecución instantánea)
        _puñetazoGanchoAction.performed += HandlePuñetazoGancho;
    }

    void OnDisable()
    {
        _jumpAction.canceled -= HandleJump;
        _jumpAction.performed -= HandleJump;
        _moveAction.performed -= HandleMove;
        _moveAction.canceled -= HandleMove;
        _puñetazoAction.started -= HandlePuñetazo; 
        _puñetazoAction.canceled -= HandlePuñetazo;
        _bloquearAction.performed -= HandleBloquear;
        _bloquearAction.canceled -= HandleBloquear;
        _agarrarAction.performed -= HandleAgarrar;
        _agarrarAction.canceled -= HandleAgarrar;
        _sentonAction.performed -= HandleSenton;
        _puñetazoGanchoAction.performed -= HandlePuñetazoGancho;
        _inputActions.Disable();
    }
    

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        jugadorLayer = LayerMask.GetMask("Player");
        capaSuelo = ~jugadorLayer;
    }

    void FixedUpdate(){
        
        if (movementNULL(movementInput) && OnGround){
            inertia = false;
        }
        Vector3 rotationInput = getRotationInput(movementInput);

        ApplyMovementLocal(movementInput, rotationInput);
        ApplyRotationLocal(rotationInput);
    }

    private Vector3 getRotationInput(Vector3 movementInput){
        if(movementNULL(movementInput)) return direction;

        direction = new Vector3(movementInput.x, 0, movementInput.z);
        if (direction.magnitude > 1f) direction.Normalize();

        return direction;
    }

    // --- FUNCIONES DE APLICACIÓN DE MOVIMIENTO Y ROTACIÓN ---

    private void ApplyMovementLocal(Vector3 movementInput, Vector3 rotationInput){
        if(movementNULL(movementInput)){
            if(OnGround){
                rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
            }else{
                if(inertia){
                    rb.linearVelocity = new Vector3(speedOnAir * direction.x, rb.linearVelocity.y, speedOnAir * direction.z);
                }else{
                    rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0);
                }
            }

            return;
        }

        rb.linearVelocity = new Vector3(rotationInput.x * speed, rb.linearVelocity.y, rotationInput.z * speed);
    }

    private bool movementNULL(Vector3 movementInput){
        return movementInput.x == 0 && movementInput.z == 0;
    }

    private void ApplyRotationLocal(Vector3 rotationInput){
        RotateModel(rotationInput);
    }

    private void RotateModel(Vector3 rotationInput){
        const float velocidadRotacion = 540f;
        float angulo = Mathf.Atan2(rotationInput.x, rotationInput.z) * Mathf.Rad2Deg;

        Quaternion rotacionObjetivo = Quaternion.Euler(0, angulo, 0);

        // Interpola suavemente hacia esa rotación
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            rotacionObjetivo,
            velocidadRotacion * Time.fixedDeltaTime
        );

        float rotacionActual = transform.eulerAngles.y;
    }

    //--------------------------- MECANICAS ------------------------------

    private void HandleMove(InputAction.CallbackContext context){
        if(isFalling){
            movementInput = Vector3.zero;
            return;
        }
        
        switch (context.phase){
            case InputActionPhase.Performed:
                Vector2 m = context.ReadValue<Vector2>();
                movementInput = new Vector3(m.x,rb.linearVelocity.y,m.y);
                break;
            case InputActionPhase.Canceled:
                movementInput = Vector3.zero;
                break;
        }
    }

    private void HandleJump(InputAction.CallbackContext context){
        switch (context.phase){
            case InputActionPhase.Performed:
                if (!OnGround) break;
                
                rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
                OnGround = false;

                break;

            case InputActionPhase.Canceled:
                if (rb.linearVelocity.y > 0){
                    rb.linearVelocity = new Vector3(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f, rb.linearVelocity.z);
                }
                break;
        }
    }

    private void HandlePuñetazo(InputAction.CallbackContext context){
        switch (context.phase){
            case InputActionPhase.Started:
                isPunching = true;
                punchStartTime = Time.time; 
                Debug.Log("Cargando puñetazo...");
                break;

            case InputActionPhase.Canceled:                
                isPunching = false;
                
                float chargeDuration = Time.time - punchStartTime;
                float clampedChargeTime = Mathf.Min(chargeDuration, MAX_CHARGE_TIME);
                float chargeRatio = clampedChargeTime / MAX_CHARGE_TIME;
                float distanciaPuñetazo = Mathf.Lerp(MIN_PUNCH_DISTANCE, MAX_PUNCH_DISTANCE, chargeRatio);

                float rotacionY = transform.eulerAngles.y;
                Vector3 dir = Quaternion.Euler(0, rotacionY, 0) * Vector3.forward;
                Vector3 nuevaPos = rb.position + dir * distanciaPuñetazo;

                rb.MovePosition(nuevaPos);
                Debug.Log($"Carga: {clampedChargeTime:F2}s. Distancia: {distanciaPuñetazo:F2}m.");

                //STUNEAR
                break;
        }
    }

    private void HandleBloquear(InputAction.CallbackContext context){
        switch (context.phase){
            case InputActionPhase.Performed: 
                isBlocking = true;
                Debug.Log("Bloqueando");
                break;

            case InputActionPhase.Canceled: 
                isBlocking = false;
                Debug.Log("Bloqueo liberado");
                break;
        }
    }

    private void HandleAgarrar(InputAction.CallbackContext context){
        switch (context.phase) {
            case InputActionPhase.Performed:
                isGrabbing = true;
                Debug.Log("Agarrando");
                // Lógica de colliders para comprobar si toca a otro jugador
                break;

            case InputActionPhase.Canceled:
                isGrabbing = false;
                Debug.Log("Agarrando");
                break;
        }
    }
    
    private void HandleSenton(InputAction.CallbackContext context){
        if (OnGround) return; 

        rb.AddForce(Vector3.down * sentonForce, ForceMode.Impulse);
        isFalling = true;
        rb.linearVelocity = new Vector3(0, rb.linearVelocity.y, 0); // Frena movimiento horizontal
        
        Debug.Log("Senton ejecutado.");
    }
    
    // -- ACCIÓN DE PUÑETAZO GANCHO (BUTTON, INSTANTÁNEA CON MOVIMIENTO) --
    private void HandlePuñetazoGancho(InputAction.CallbackContext context){        
        if (!OnGround) return; 

        Debug.Log("Puñetazo Gancho ejecutado.");

        Vector3 dir = Quaternion.Euler(0, transform.eulerAngles.y, 0) * Vector3.forward;
        Vector3 nuevaPos = rb.position + dir * puñetazoGanchoDistance;

        rb.MovePosition(nuevaPos);

        // Disparar raycast para stuneo aquí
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

    void OnTriggerEnter(Collider other){
        //HACER QUE EL COLLIDER TRIGGER SEA UN POCO MAS PEQUEÑO QUE EL COLLIDER BUENO
        OnGround = true;
        inertia = false;
    }

    void OnTriggerExit(Collider other){
        //HACER QUE EL COLLIDER TRIGGER SEA UN POCO MAS PEQUEÑO QUE EL COLLIDER BUENO
        OnGround = false;
        inertia = !movementNULL(movementInput);
        //CAPTURAR EL INPUT DESDE QUE DEJA DE TOCAR LA SUPERFICIE
    }
}
