using UnityEngine;

// Poeira no ar: so aparece quando a lanterna ilumina.
public class Poeira : MonoBehaviour
{
    const int Quantidade = 35;
    readonly Transform[] graos = new Transform[Quantidade];
    Transform jogador;

    public void Preparar(Transform quem)
    {
        jogador = quem;
        Material comum = null;
        for (int i = 0; i < Quantidade; i++)
        {
            GameObject grao = Cenario.Forma(PrimitiveType.Cube, transform, Vector3.zero, Vector3.one * Random.Range(0.004f, 0.009f), Color.white);
            Renderer r = grao.GetComponent<Renderer>();
            if (comum == null) comum = r.material;
            else r.sharedMaterial = comum;
            graos[i] = grao.transform;
            graos[i].position = jogador.position + new Vector3(Random.Range(-1.6f, 1.6f), Random.Range(0.5f, 2.6f), Random.Range(-3f, 5f));
        }
    }

    void Update()
    {
        if (jogador == null) return;
        for (int i = 0; i < Quantidade; i++)
        {
            Vector3 p = graos[i].position;
            p.x += Mathf.Sin(Time.time * 0.5f + i) * 0.04f * Time.deltaTime;
            p.y -= (0.03f + i % 5 * 0.008f) * Time.deltaTime;
            if (p.y < 0.4f) p.y = 2.6f;
            // Se o jogador mudou de corredor, a poeira vai junto.
            if (Mathf.Abs(p.z - jogador.position.z) > 6f) p.z = jogador.position.z + Random.Range(-3f, 5f);
            graos[i].position = p;
        }
    }
}
