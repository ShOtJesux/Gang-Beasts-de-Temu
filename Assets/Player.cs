using UnityEngine;

public class Player : MonoBehaviour
{
    Rigidbody rb;
    const float speed = 7f;
    const float jumpForce = 7f;

    public float distanciaRayo;
    int jugadorLayer;
    private LayerMask capaSuelo;
    public Vector3 direction;

    public bool quieto;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        distanciaRayo = transform.localScale.y + 0.1f;
        jugadorLayer = LayerMask.GetMask("Player");
        capaSuelo = ~jugadorLayer;
    }

    void Update()
    {
        float X = Input.GetAxisRaw("HorizontalKeyboard") + Input.GetAxisRaw("HorizontalJoystick");
        float Z = Input.GetAxisRaw("VerticalKeyboard") + Input.GetAxisRaw("VerticalJoystick");

        if(X == 0 && Z == 0){
            quieto = true;
        }else{
            quieto = false;
            direction = new Vector3(X, 0, Z);
        }

        if (direction.magnitude > 1f) direction.Normalize();

        //------------ MECANICAS -------------

        if(Input.GetButtonDown("Salto")){
            Salto();
        }

        if(Input.GetButtonDown("Puñetazo")){
            Puñetazo();
        }

        //------------------------------------
    }

    void FixedUpdate(){
        if (quieto){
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

    void Salto(){
        if(isOnGround()){
            rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        }
    }

    void Puñetazo(){
        Debug.Log("puñetazo");
        float rotacionY = transform.eulerAngles.y;
        Vector3 dir = Quaternion.Euler(0, rotacionY, 0) * Vector3.forward;

        float distanciaPuñetazo = 0.5f; // distancia fija a avanzar (variable)
        Vector3 nuevaPos = rb.position + dir * distanciaPuñetazo;

        rb.MovePosition(nuevaPos);
        //Golpear a otro
        //Aturdir
        //Cargar puñetazo
    }

    //--------------------------------------------------------------------

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawLine(transform.position, transform.position + Vector3.down * distanciaRayo);
    }
}
