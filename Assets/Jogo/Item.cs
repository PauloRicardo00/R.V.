using UnityEngine;

// Item que cai do zumbi: kit medico ou arma. O jogador pega olhando para ele.
public class Item : MonoBehaviour
{
    public enum Tipo { KitMedico, Rifle, Escopeta, Sniper }

    public Tipo tipo;
    public float olhando;
    float tempoDeVida = 15f;

    public void Preparar(Tipo novoTipo)
    {
        tipo = novoTipo;
        if (tipo == Tipo.KitMedico)
        {
            Cenario.Forma(PrimitiveType.Cube, transform, Vector3.zero, new Vector3(0.45f, 0.3f, 0.3f), Color.white);
            Cenario.Forma(PrimitiveType.Cube, transform, new Vector3(0, 0, -0.16f), new Vector3(0.22f, 0.07f, 0.02f), Color.red);
            Cenario.Forma(PrimitiveType.Cube, transform, new Vector3(0, 0, -0.16f), new Vector3(0.07f, 0.22f, 0.02f), Color.red);
        }
        else
        {
            string modelo = tipo == Tipo.Rifle ? "Gun-AK47" : tipo == Tipo.Escopeta ? "ShotGun" : "Sniper";
            if (Modelos.Arma(modelo, 0.8f, transform) != null) return;

            Color cor = tipo == Tipo.Rifle ? new Color(1f, 0.8f, 0.1f) : new Color(1f, 0.4f, 0.1f);
            float grossura = tipo == Tipo.Rifle ? 0.12f : 0.18f;
            Cenario.Forma(PrimitiveType.Cube, transform, Vector3.zero, new Vector3(0.7f, grossura, grossura), cor);
            Cenario.Forma(PrimitiveType.Cube, transform, new Vector3(-0.2f, -0.17f, 0), new Vector3(0.12f, 0.25f, 0.1f), cor);
        }
    }

    void Update()
    {
        tempoDeVida -= Time.deltaTime;
        transform.Rotate(0, 90 * Time.deltaTime, 0);
        if (tempoDeVida <= 0) Destroy(gameObject);
    }
}
