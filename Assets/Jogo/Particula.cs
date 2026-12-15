using UnityEngine;

// Gotinha que voa quando o zumbi leva tiro e some logo depois.
public class Particula : MonoBehaviour
{
    Vector3 velocidade;
    float vida = 0.45f;

    public static void Espirrar(Transform pai, Vector3 onde, int quantidade)
    {
        for (int i = 0; i < quantidade; i++)
        {
            GameObject gota = Cenario.Forma(PrimitiveType.Cube, pai, onde, Vector3.one * Random.Range(0.025f, 0.05f), Color.white);
            Cenario.Brilhar(gota, new Color(0.35f, 0.02f, 0.02f));
            gota.AddComponent<Particula>().velocidade = new Vector3(Random.Range(-1f, 1f), Random.Range(0f, 1.8f), Random.Range(-1f, 1f));
        }
    }

    void Update()
    {
        velocidade += Vector3.down * 7f * Time.deltaTime;
        transform.position += velocidade * Time.deltaTime;
        vida -= Time.deltaTime;
        if (vida <= 0) Destroy(gameObject);
    }
}
