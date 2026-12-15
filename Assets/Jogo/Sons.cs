using UnityEngine;

// Sons simples criados pelo proprio codigo (nao precisa baixar arquivo).
public static class Sons
{
    const int Taxa = 22050;
    static AudioClip tiro, grunhido, dor, porta, fundo, batida;

    public static AudioClip Tiro { get { return tiro ? tiro : tiro = Criar("tiro", 0.18f, (t, p) => Ruido() * Mathf.Exp(-t * 28f)); } }
    public static AudioClip Grunhido { get { return grunhido ? grunhido : grunhido = Criar("grunhido", 0.9f, (t, p) =>
        (((t * (85f + 12f * Mathf.Sin(t * 17f))) % 1f) * 2f - 1f + Ruido() * 0.35f) * Mathf.Sin(p * Mathf.PI) * 0.7f); } }
    public static AudioClip Dor { get { return Real("dor") ?? DorCriada; } }
    static AudioClip DorCriada { get { return dor ? dor : dor = Criar("dor", 0.25f, (t, p) => Mathf.Sin(t * 2f * Mathf.PI * 70f) * (1f - p)); } }
    public static AudioClip Porta { get { return porta ? porta : porta = Criar("porta", 1.1f, (t, p) =>
        (Ruido() * 0.25f + Mathf.Sin(t * 2f * Mathf.PI * 45f) * 0.5f) * Mathf.Sin(p * Mathf.PI)); } }

    // Zumbido grave que fica repetindo. As frequencias fecham um ciclo certo em 4 s.
    public static AudioClip Fundo { get { return fundo ? fundo : fundo = Criar("fundo", 4f, (t, p) =>
        Mathf.Sin(t * 2f * Mathf.PI * 55f) * 0.35f + Mathf.Sin(t * 2f * Mathf.PI * 82.5f) * 0.2f * Mathf.Sin(t * Mathf.PI * 0.5f)
        + Mathf.Sin(t * 2f * Mathf.PI * 110.25f) * 0.12f + Ruido() * 0.04f); } }
    // Duas batidas de coracao, para quando a vida esta baixa.
    public static AudioClip Batida { get { return batida ? batida : batida = Criar("batida", 0.45f, (t, p) =>
        Mathf.Sin(t * 2f * Mathf.PI * 55f) * (Mathf.Exp(-t * 25f) + (t > 0.22f ? Mathf.Exp(-(t - 0.22f) * 25f) : 0f))); } }

    // Sons de verdade (pasta Resources/Sons). Se faltar algum, usa o criado por codigo.
    static AudioClip[] reais;
    static float proximoSusto;

    // Escolhe um clipe qualquer cujo nome comeca com o prefixo (nasce_1, nasce_2...).
    public static AudioClip Real(string prefixo)
    {
        if (reais == null) reais = Resources.LoadAll<AudioClip>("Sons");
        int achados = 0;
        foreach (AudioClip c in reais) if (c.name.StartsWith(prefixo)) achados++;
        if (achados == 0) return null;
        int sorteio = Random.Range(0, achados);
        foreach (AudioClip c in reais)
            if (c.name.StartsWith(prefixo) && sorteio-- == 0) return c;
        return null;
    }

    public static AudioClip Nasce { get { return Real("nasce") ?? Grunhido; } }
    public static AudioClip Morte { get { return Real("morte"); } }
    public static AudioClip Rosnado { get { return Real("rosnado") ?? Grunhido; } }
    // Passos: "leve", "medio" ou "pesado".
    public static AudioClip Passo(string tipo) { return Real("passo_" + tipo); }
    // Zumbi levando tiro (arquivos zumbi_dor_1, zumbi_dor_2...). Sem arquivo, fica em silencio.
    public static AudioClip ZumbiDor { get { return Real("zumbi_dor"); } }
    public static AudioClip Faca { get { return Real("faca"); } }
    // Som do tiro de cada arma (se faltar o arquivo, usa o criado por codigo).
    public static AudioClip TiroDa(string arma) { return Real("tiro_" + arma) ?? Tiro; }
    public static AudioClip Ataque { get { return Real("ataque"); } }
    public static AudioClip Chefe { get { return Real("chefe") ?? Grunhido; } }

    // O grito de susto nao toca sempre: so de vez em quando, com pausa entre um e outro.
    public static AudioClip Susto()
    {
        if (Time.time < proximoSusto || Random.value > 0.45f) return null;
        AudioClip clipe = Real("susto");
        if (clipe != null) proximoSusto = Time.time + 7f;
        return clipe;
    }

    // Toca um som vindo de um lugar do mapa.
    public static void Tocar(AudioClip clipe, Vector3 onde, float volume = 1f, Transform pai = null)
    {
        if (clipe == null) return;
        GameObject obj = new GameObject("Som");
        obj.transform.position = onde;
        // Se tiver "pai" (o zumbi), o som anda junto e some quando o zumbi morre.
        if (pai != null) obj.transform.SetParent(pai, true);
        AudioSource fonte = obj.AddComponent<AudioSource>();
        fonte.clip = clipe;
        fonte.volume = volume;
        fonte.spatialBlend = 1f;
        fonte.minDistance = 6f;
        fonte.Play();
        Object.Destroy(obj, clipe.length + 0.1f);
    }

    static float Ruido() { return Random.value * 2f - 1f; }

    static AudioClip Criar(string nome, float duracao, System.Func<float, float, float> onda)
    {
        float[] amostras = new float[(int)(Taxa * duracao)];
        for (int i = 0; i < amostras.Length; i++)
            amostras[i] = Mathf.Clamp(onda(i / (float)Taxa, i / (float)amostras.Length), -1f, 1f);
        AudioClip clipe = AudioClip.Create(nome, amostras.Length, 1, Taxa, false);
        clipe.SetData(amostras, 0);
        return clipe;
    }
}
