using System.Collections.Generic;
using UnityEngine;

// Um dos 5 corredores do jogo.
public class Estagio
{
    public GameObject raiz;
    public float inicio;                 // posicao z onde o corredor comeca
    public GameObject portao;            // fecha a saida ate a onda acabar
    public readonly List<Vector3> portas = new List<Vector3>(); // x = lado (-1 ou 1), z = porta
    public Light lampada;                // lampada do teto, que pisca
    public Renderer vidro;               // a parte da lampada que brilha
    public float forca;                  // intensidade normal da lampada
    public Color cor;

    public float Jogador { get { return inicio + 6f; } }
}

// Monta os corredores, a decoracao e as luzes.
public static class Cenario
{
    public const int Total = 5;
    public const float Comprimento = 16f;   // cada corredor
    public static readonly string[] Nomes = { "Recepção", "Ala dos leitos", "Sem energia", "Ala destruída", "Saída" };

    static Material materialBase;

    // Cria uma forma simples (cubo, esfera, capsula) com cor, sem colisor.
    public static GameObject Forma(PrimitiveType tipo, Transform pai, Vector3 posicao, Vector3 tamanho, Color cor)
    {
        GameObject obj = GameObject.CreatePrimitive(tipo);
        Collider colisor = obj.GetComponent<Collider>();
        if (colisor != null) Object.Destroy(colisor);
        obj.transform.SetParent(pai, false);
        obj.transform.localPosition = posicao;
        obj.transform.localScale = tamanho;
        Pintar(obj, cor);
        return obj;
    }

    public static void Pintar(GameObject obj, Color cor)
    {
        if (materialBase == null) materialBase = Resources.Load<Material>("Base");
        Renderer r = obj.GetComponent<Renderer>();
        if (materialBase != null) r.material = materialBase;
        r.material.color = cor;
    }

    // Cor que brilha sozinha, sem depender das luzes.
    public static void Brilhar(GameObject obj, Color cor)
    {
        Material luz = Resources.Load<Material>("Luz");
        Renderer r = obj.GetComponent<Renderer>();
        if (luz != null) r.material = luz;
        r.material.color = cor;
    }

    public static Estagio[] Montar(Transform pai)
    {
        Estagio[] estagios = new Estagio[Total];
        for (int i = 0; i < Total; i++)
        {
            Estagio e = new Estagio();
            e.inicio = i * Comprimento;
            e.raiz = new GameObject("Corredor " + (i + 1));
            e.raiz.transform.SetParent(pai, false);
            Paredes(e);
            Decorar(e, i);
            Luzes(e, i);
            estagios[i] = e;
        }
        return estagios;
    }

    // Aumente para clarear o jogo todo, diminua para escurecer.
    public const float Brilho = 0.65f;

    // Luz e nevoa de cada corredor. O teto e fechado, por isso nada faz sombra.
    public static void Ambiente(int i)
    {
        float[] sol = { 0.12f, 0.08f, 0.01f, 0.05f, 0.03f };
        Color[] ambiente =
        {
            new Color(0.17f, 0.17f, 0.19f), new Color(0.11f, 0.13f, 0.17f), new Color(0.035f, 0.035f, 0.06f),
            new Color(0.11f, 0.08f, 0.06f), new Color(0.1f, 0.045f, 0.045f)
        };
        float[] reflexo = { 0.15f, 0.1f, 0.02f, 0.08f, 0.06f };

        foreach (Light luz in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (luz.type != LightType.Directional) continue;
            luz.shadows = LightShadows.None;
            luz.intensity = sol[i] * Brilho;
        }
        Color a = ambiente[i];
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(a.r * Brilho, a.g * Brilho, a.b * Brilho);
        RenderSettings.reflectionIntensity = reflexo[i] * Brilho;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = Nevoa(i);
        RenderSettings.fogDensity = new float[] { 0.115f, 0.135f, 0.17f, 0.14f, 0.14f }[i];
    }

    public static Color Nevoa(int i)
    {
        Color[] cores =
        {
            new Color(0.02f, 0.022f, 0.028f), new Color(0.012f, 0.018f, 0.03f), new Color(0.004f, 0.004f, 0.01f),
            new Color(0.028f, 0.017f, 0.009f), new Color(0.035f, 0.004f, 0.004f)
        };
        return cores[i];
    }

    // Uma lampada so por corredor, na frente do jogador.
    static void Luzes(Estagio e, int i)
    {
        Color[] cores =
        {
            new Color(1f, 0.9f, 0.7f), new Color(0.65f, 0.8f, 1f), new Color(0.3f, 0.4f, 0.9f),
            new Color(1f, 0.55f, 0.2f), new Color(1f, 0.1f, 0.06f)
        };
        float[] forca = { 2.4f, 1.8f, 1f, 2.4f, 3f };
        e.cor = cores[i];
        e.forca = forca[i];

        GameObject obj = new GameObject("Luz");
        obj.transform.SetParent(e.raiz.transform, false);
        obj.transform.localPosition = new Vector3(0, 2.6f, e.inicio + 10.5f);
        e.lampada = obj.AddComponent<Light>();
        e.lampada.type = LightType.Point;
        e.lampada.color = e.cor;
        e.lampada.intensity = e.forca;
        e.lampada.range = 9f;

        GameObject vidro = Forma(PrimitiveType.Cube, e.raiz.transform, new Vector3(0, 2.94f, e.inicio + 10.5f), new Vector3(1f, 0.05f, 0.25f), Color.white);
        Brilhar(vidro, e.cor);
        e.vidro = vidro.GetComponent<Renderer>();
    }

    static void Paredes(Estagio e)
    {
        Transform pai = e.raiz.transform;
        GameObject reto = Resources.Load<GameObject>("Hospital/Corridor_Straight");
        GameObject esquerda = Resources.Load<GameObject>("Hospital/Corridor_Door_L");
        GameObject direita = Resources.Load<GameObject>("Hospital/Corridor_Door_R");

        if (reto != null)
        {
            for (int k = 0; k < 8; k++)
            {
                GameObject modelo = reto;
                if ((k == 1 || k == 6) && esquerda != null) modelo = esquerda;
                if (k == 4 && direita != null) modelo = direita;
                GameObject peca = Peca(modelo, pai, e.inicio + k * 2);

                foreach (Renderer parte in peca.GetComponentsInChildren<Renderer>())
                {
                    if (!parte.name.StartsWith("Wall_Hall_Door")) continue;
                    Vector3 centro = parte.bounds.center;
                    e.portas.Add(new Vector3(Mathf.Sign(centro.x), 0, centro.z));
                }
            }
        }
        else
        {
            // Sem o pacote do hospital: corredor simples feito de blocos.
            float meio = e.inicio + Comprimento / 2f;
            Forma(PrimitiveType.Cube, pai, new Vector3(0, -0.1f, meio), new Vector3(4, 0.2f, Comprimento), new Color(0.25f, 0.25f, 0.27f));
            Forma(PrimitiveType.Cube, pai, new Vector3(-2, 1.5f, meio), new Vector3(0.2f, 3, Comprimento), new Color(0.45f, 0.36f, 0.28f));
            Forma(PrimitiveType.Cube, pai, new Vector3(2, 1.5f, meio), new Vector3(0.2f, 3, Comprimento), new Color(0.45f, 0.36f, 0.28f));
        }

        Color fundo = new Color(0.18f, 0.22f, 0.2f);
        if (e.inicio == 0) Forma(PrimitiveType.Cube, pai, new Vector3(0, 1.5f, -0.1f), new Vector3(4, 3, 0.2f), fundo);

        // Portao no fim do corredor, com um friso em cada folha.
        float fim = e.inicio + Comprimento;
        e.portao = new GameObject("Portao");
        e.portao.transform.SetParent(pai, false);
        e.portao.transform.localPosition = new Vector3(0, 0, fim);
        Transform p = e.portao.transform;
        Forma(PrimitiveType.Cube, p, new Vector3(-0.96f, 1.5f, 0), new Vector3(1.9f, 3, 0.12f), fundo);
        Forma(PrimitiveType.Cube, p, new Vector3(0.96f, 1.5f, 0), new Vector3(1.9f, 3, 0.12f), fundo);
        Color friso = new Color(0.55f, 0.5f, 0.1f);
        Forma(PrimitiveType.Cube, p, new Vector3(0, 1.1f, -0.08f), new Vector3(3.8f, 0.15f, 0.03f), friso);
    }

    // Coloca uma peca atravessada certa (4 m de largura) a partir de z.
    static GameObject Peca(GameObject modelo, Transform pai, float z)
    {
        GameObject suporte = new GameObject("Peca");
        suporte.transform.SetParent(pai, false);
        Object.Instantiate(modelo, suporte.transform, false);

        Bounds caixa = Caixa(suporte);
        if (caixa.size.x < caixa.size.z)
        {
            suporte.transform.Rotate(0, 90, 0);
            caixa = Caixa(suporte);
        }
        suporte.transform.position += new Vector3(-caixa.center.x, -0.1f - caixa.min.y, z - caixa.min.z);
        return suporte;
    }

    static Bounds Caixa(GameObject obj)
    {
        Renderer[] partes = obj.GetComponentsInChildren<Renderer>();
        Bounds caixa = new Bounds(obj.transform.position, Vector3.zero);
        for (int i = 0; i < partes.Length; i++)
        {
            if (i == 0) caixa = partes[i].bounds;
            else caixa.Encapsulate(partes[i].bounds);
        }
        return caixa;
    }

    // Coloca um objeto do hospital: centro em (x, z) e base na altura y.
    // Se "encostar" for verdadeiro, x e o lado (-1 ou 1) e o objeto vai ate a parede.
    static void Objeto(Estagio e, string nome, float x, float y, float z, float giro, bool encostar = false)
    {
        GameObject modelo = Resources.Load<GameObject>("Hospital/Props/" + nome);
        if (modelo == null) return;

        GameObject suporte = new GameObject(nome);
        suporte.transform.SetParent(e.raiz.transform, false);
        Object.Instantiate(modelo, suporte.transform, false);
        suporte.transform.Rotate(0, giro, 0);

        Bounds caixa = Caixa(suporte);
        if (encostar) x = Mathf.Sign(x) * (1.87f - caixa.extents.x);
        suporte.transform.position += new Vector3(x - caixa.center.x, y - caixa.min.y, e.inicio + z - caixa.center.z);
    }

    // Quadro com imagem transparente (pichacao, manchas, papeis).
    static void Imagem(Estagio e, string textura, Vector3 posicao, Vector3 giro, float largura, float altura, Color? cor = null)
    {
        Texture2D imagem = Resources.Load<Texture2D>("Hospital/Textures/" + textura);
        Material material = Resources.Load<Material>("Decalque");
        if (imagem == null || material == null) return;

        GameObject quadro = Forma(PrimitiveType.Quad, e.raiz.transform, new Vector3(posicao.x, posicao.y, e.inicio + posicao.z), new Vector3(largura, altura, 1), Color.white);
        quadro.transform.localRotation = Quaternion.Euler(giro.x, giro.y, giro.z);
        Renderer r = quadro.GetComponent<Renderer>();
        r.material = material;
        r.material.mainTexture = imagem;
        if (cor.HasValue) r.material.color = cor.Value;
    }

    static void Decorar(Estagio e, int i)
    {
        Vector3 chao = new Vector3(90, 0, 0);
        Vector3 paredeDireita = new Vector3(0, 90, 0);
        Vector3 paredeEsquerda = new Vector3(0, -90, 0);

        // Manchas escuras no chao e nas paredes, mais a cada corredor.
        Color sangue = new Color(0.22f, 0.015f, 0.01f);
        for (int m = 0; m < i + 1; m++)
        {
            float lado = m % 2 == 0 ? -1f : 1f;
            Imagem(e, "A_Water_Stain", new Vector3(lado * 0.6f, 0.015f + m * 0.001f, 7.5f + m * 1.6f), chao, 1.1f, 1.1f, sangue);
            if (i >= 2)
                Imagem(e, "A_Water_Stain", new Vector3(lado * 1.86f, 1.2f, 6.5f + m * 1.5f), lado > 0 ? paredeDireita : paredeEsquerda, 0.9f, 0.9f, sangue);
        }

        if (i == 0) // Recepcao
        {
            Objeto(e, "FUR_BeamSeating_3", -1, 0, 5, 90, true);
            Objeto(e, "FUR_BeamSeating_3", 1, 0, 11, -90, true);
            Objeto(e, "PRP_Bin_A", 1, 0, 6.5f, 0, true);
            Objeto(e, "FIX_WallClock", 1, 2.1f, 7, -90, true);
            Imagem(e, "T_G_Poster_Anatomy", new Vector3(-1.87f, 1.7f, 7), paredeEsquerda, 0.7f, 1f);
            Imagem(e, "A_Paper_Scatter", new Vector3(0.4f, 0.01f, 10), chao, 1.8f, 1.8f);
        }
        else if (i == 1) // Ala dos leitos
        {
            Objeto(e, "MED_Stretcher_A", -1, 0, 5, 0, true);
            Objeto(e, "MED_Bed_A", 1, 0, 6, 180, true);
            Objeto(e, "MED_IVPole_A", 0.9f, 0, 4.6f, 0);
            Objeto(e, "MED_Wheelchair", -1.1f, 0, 11, 35);
            Objeto(e, "MED_BedsideCabinet_A", 1, 0, 11, -90, true);
            Imagem(e, "A_Water_Stain", new Vector3(-0.3f, 0.01f, 9), chao, 1.6f, 1.6f);
        }
        else if (i == 2) // Sem energia
        {
            Objeto(e, "MED_Wheelchair", 0.9f, 0, 9, -130);
            Objeto(e, "MED_Stretcher_A", 1, 0, 5.5f, 0, true);
            Objeto(e, "MED_IVPole_A", -1.4f, 0, 11.5f, 0);
            Imagem(e, "A_Paper_Scatter", new Vector3(-0.5f, 0.01f, 8), chao, 2f, 2f);
            Imagem(e, "A_Water_Stain", new Vector3(1.87f, 1.4f, 7), paredeDireita, 1.2f, 1.2f);
        }
        else if (i == 3) // Ala destruida
        {
            Objeto(e, "ARC_CeilingDebris", -1, 2.15f, 5, 0, true);
            Objeto(e, "ARC_CeilingDebris", 1, 2.15f, 11, 180, true);
            Objeto(e, "ARC_PipeRun_2m", 1, 2.4f, 5, 90, true);
            Objeto(e, "ARC_PipeRun_2m", -1, 2.4f, 11, 90, true);
            Objeto(e, "DEB_CeilingTile_A", -0.8f, 0, 9, 40);
            Objeto(e, "DEB_WoodPlank", 0.6f, 0, 11, 65);
            Objeto(e, "DEB_WoodPlank", -1.2f, 0, 6, -20);
            Objeto(e, "DEB_Plaster", 1.1f, 0, 7, 0);
            Objeto(e, "DEB_Plaster", -0.4f, 0, 12, 90);
            Objeto(e, "DEB_Cardboard", 1.4f, 0, 5, 30);
            Imagem(e, "A_Dirt_Floor", new Vector3(0, 0.01f, 8), chao, 3f, 3f);
            Imagem(e, "A_Dirt_Floor", new Vector3(0.5f, 0.012f, 12), chao, 2f, 2f);
        }
        else // Saida
        {
            Objeto(e, "MED_Bed_A", -1, 0, 5.5f, 0, true);
            Objeto(e, "MED_Wheelchair", 1.1f, 0, 11, 120);
            Objeto(e, "FIX_ExitSign", 0, 2.55f, 15.85f, 180);
            Imagem(e, "A_Graffiti_DontLeave", new Vector3(1.87f, 1.6f, 7), paredeDireita, 1.9f, 1.2f);
            Imagem(e, "A_Dirt_Floor", new Vector3(0, 0.01f, 10), chao, 2.5f, 2.5f);
        }
    }
}
