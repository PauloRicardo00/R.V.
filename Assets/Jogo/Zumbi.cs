using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Um zumbi: anda ate o jogador, ataca quando chega perto e cai quando morre.
// Usa os modelos da Polyy; se nao achar, monta um zumbi de blocos.
public class Zumbi : MonoBehaviour
{
    static readonly string[] Nomes = { "zombie_cop", "zombie_overalls", "zombie_rotten_suit", "zombie_bloater", "zombie_green_sweater" };
    static readonly float[] Alturas = { 1.8f, 1.25f, 1.75f, 1.75f, 1.72f };

    JogoZumbi jogo;
    int vida;
    float velocidade;
    float proximoAtaque;
    float piscar;
    float altura = 1.75f;
    float tempoMorto = -1f;
    Transform visual;
    float escala = 1f;
    int dano = 8;
    float proximoRosnado;
    string tipoPasso = "medio";
    float proximoPasso;
    AudioSource passos;
    bool assustou;
    Vector3? saida;                      // ponto para passar pela porta antes de ir ao jogador

    // Animacao (o importador pode criar do tipo antigo ou do novo).
    AnimationClip andar;
    AnimationClip atacar;
    AnimationClip atual;
    Animation antiga;
    Animator animador;
    PlayableGraph grafo;
    AnimationClipPlayable tocando;

    public Vector3 Centro { get { return transform.position + Vector3.up * altura * escala * 0.63f; } }
    public Vector3 Topo { get { return transform.position + Vector3.up * altura * escala * 0.9f; } }
    public float Escala { get { return escala; } }

    public void SairPor(Vector3 ponto)
    {
        saida = ponto;
    }

    // O chefe: maior, aguenta muito mais e bate mais forte.
    public void VirarChefe()
    {
        escala = 1.35f;
        transform.localScale = Vector3.one * escala;
        dano = 15;
    }

    public void Preparar(JogoZumbi dono, int vidaInicial, float velocidadeInicial, bool chefe = false)
    {
        jogo = dono;
        vida = vidaInicial;
        velocidade = velocidadeInicial;

        visual = new GameObject("Visual").transform;
        visual.SetParent(transform, false);

        int sorteio = chefe ? 3 : Random.Range(0, Nomes.Length);
        // Peso dos passos: o chefe e o grandao fazem passos pesados, os menores leves.
        tipoPasso = sorteio == 3 ? "pesado" : (sorteio == 1 || sorteio == 4) ? "leve" : "medio";
        if (chefe) VirarChefe();
        GameObject modelo = Resources.Load<GameObject>("Zumbis/" + Nomes[sorteio]);
        if (modelo == null)
        {
            Blocos();
            return;
        }

        altura = Alturas[sorteio];
        GameObject corpo = Instantiate(modelo, visual, false);
        foreach (AnimationClip clipe in Resources.LoadAll<AnimationClip>("Zumbis/" + Nomes[sorteio]))
        {
            if (clipe.name.Contains("Shamble")) andar = clipe;
            if (clipe.name.Contains("Attack")) atacar = clipe;
        }
        if (andar == null) return;

        if (andar.legacy)
        {
            antiga = corpo.GetComponent<Animation>();
            if (antiga == null) antiga = corpo.AddComponent<Animation>();
            antiga.AddClip(andar, andar.name);
            if (atacar != null) antiga.AddClip(atacar, atacar.name);
        }
        else
        {
            animador = corpo.GetComponentInChildren<Animator>();
            if (animador == null) animador = corpo.AddComponent<Animator>();
            animador.applyRootMotion = false;
        }
        Tocar(andar);
    }

    // Dois pontinhos que brilham sozinhos, na altura da cabeca.
    void Olhos(bool chefe)
    {
        Color cor = chefe || Random.value < 0.6f ? new Color(1f, 0.08f, 0.04f) : new Color(1f, 0.85f, 0.1f);
        for (int lado = -1; lado <= 1; lado += 2)
        {
            GameObject olho = Cenario.Forma(PrimitiveType.Cube, visual, new Vector3(lado * 0.07f, altura * 0.93f, 0.1f), Vector3.one * (chefe ? 0.06f : 0.045f), cor);
            Cenario.Brilhar(olho, cor);
        }
    }

    void Blocos()
    {
        Color verde = new Color(0.25f, 0.55f, 0.2f);
        Color pele = new Color(0.45f, 0.7f, 0.35f);
        Color calca = new Color(0.2f, 0.2f, 0.4f);
        Cenario.Forma(PrimitiveType.Cube, visual, new Vector3(0, 1.05f, 0), new Vector3(0.6f, 0.7f, 0.35f), verde);
        Cenario.Forma(PrimitiveType.Cube, visual, new Vector3(0, 1.62f, 0), new Vector3(0.45f, 0.45f, 0.45f), pele);
        Cenario.Forma(PrimitiveType.Cube, visual, new Vector3(-0.1f, 1.67f, 0.23f), new Vector3(0.08f, 0.08f, 0.02f), Color.red);
        Cenario.Forma(PrimitiveType.Cube, visual, new Vector3(0.1f, 1.67f, 0.23f), new Vector3(0.08f, 0.08f, 0.02f), Color.red);
        Cenario.Forma(PrimitiveType.Cube, visual, new Vector3(-0.15f, 0.35f, 0), new Vector3(0.22f, 0.7f, 0.25f), calca);
        Cenario.Forma(PrimitiveType.Cube, visual, new Vector3(0.15f, 0.35f, 0), new Vector3(0.22f, 0.7f, 0.25f), calca);
        Cenario.Forma(PrimitiveType.Cube, visual, new Vector3(-0.4f, 1.25f, 0.3f), new Vector3(0.15f, 0.15f, 0.7f), pele);
        Cenario.Forma(PrimitiveType.Cube, visual, new Vector3(0.4f, 1.25f, 0.3f), new Vector3(0.15f, 0.15f, 0.7f), pele);
    }

    // Toca um passo a cada passada, so se o zumbi estiver perto o bastante para ouvir.
    void Passear()
    {
        proximoPasso -= Time.deltaTime;
        if (proximoPasso > 0) return;
        proximoPasso = (tipoPasso == "pesado" ? 0.95f : 0.6f) / Mathf.Max(0.3f, velocidade);
        if (Vector3.Distance(transform.position, jogo.PosicaoJogador) > 12f) return;

        if (passos == null)
        {
            GameObject obj = new GameObject("Passos");
            obj.transform.SetParent(transform, false);
            passos = obj.AddComponent<AudioSource>();
            passos.spatialBlend = 1f;
            passos.minDistance = 2f;
            passos.maxDistance = 14f;
        }
        float volume = tipoPasso == "pesado" ? 0.8f : tipoPasso == "leve" ? 0.35f : 0.5f;
        AudioClip clipe = Sons.Passo(tipoPasso);
        if (clipe != null) passos.PlayOneShot(clipe, volume);
    }

    void Tocar(AnimationClip clipe)
    {
        if (clipe == null || clipe == atual) return;
        atual = clipe;
        if (antiga != null)
        {
            antiga[clipe.name].wrapMode = WrapMode.Loop;
            antiga.Play(clipe.name);
        }
        else if (animador != null)
        {
            if (grafo.IsValid()) grafo.Destroy();
            tocando = AnimationPlayableUtilities.PlayClip(animador, clipe, out grafo);
        }
    }

    public void LevarDano(int dano)
    {
        vida -= dano;
        piscar = 0.1f;
        // Geme de vez em quando ao levar tiro (nao em todo tiro, para nao virar barulheira).
        if (vida > 0 && Random.value < 0.3f) Sons.Tocar(Sons.ZumbiDor, transform.position + Vector3.up * 1.5f, 0.6f, transform);
        if (vida <= 0) jogo.ZumbiMorreu(this);
    }

    // Para de andar e cai para tras antes de sumir.
    public void Morrer()
    {
        // Calar tudo o que este zumbi estava falando (grito, rosnado, ataque).
        foreach (AudioSource voz in GetComponentsInChildren<AudioSource>()) Destroy(voz.gameObject);
        tempoMorto = 0;
        if (antiga != null) antiga.Stop();
        if (grafo.IsValid()) grafo.Stop();
    }

    void Update()
    {
        if (jogo == null) return;

        if (tempoMorto >= 0)
        {
            tempoMorto += Time.deltaTime;
            visual.localRotation = Quaternion.Euler(-90 * Mathf.Clamp01(tempoMorto / 0.6f), 0, 0);
            if (tempoMorto > 1.5f) Destroy(gameObject);
            return;
        }
        if (jogo.Acabou) return;

        // Encolhe um pouco quando leva tiro.
        piscar -= Time.deltaTime;
        visual.localScale = Vector3.one * (piscar > 0 ? 0.94f : 1f);

        // A animacao nova nao repete sozinha.
        if (grafo.IsValid() && atual != null && tocando.GetTime() >= atual.length)
            tocando.SetTime(tocando.GetTime() % atual.length);

        // Se veio de uma porta, primeiro entra no corredor.
        if (saida.HasValue)
        {
            Vector3 ate = saida.Value - transform.position;
            Tocar(andar);
            Passear();
            transform.rotation = Quaternion.LookRotation(ate);
            transform.position = Vector3.MoveTowards(transform.position, saida.Value, velocidade * Time.deltaTime);
            if (ate.magnitude < 0.05f) saida = null;
            return;
        }

        Vector3 alvo = jogo.PosicaoJogador;
        alvo.y = 0;
        Vector3 caminho = alvo - transform.position;

        // Rosna de vez em quando e grita quando chega perto (so alguns zumbis).
        proximoRosnado -= Time.deltaTime;
        if (proximoRosnado <= 0)
        {
            proximoRosnado = Random.Range(5f, 10f);
            Sons.Tocar(Sons.Rosnado, transform.position + Vector3.up * 1.5f, 0.5f, transform);
        }
        if (!assustou && caminho.magnitude < 3.2f)
        {
            assustou = true;
            Sons.Tocar(Sons.Susto(), transform.position + Vector3.up * 1.5f, 0.9f, transform);
        }

        if (caminho.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(caminho);

        if (caminho.magnitude > 1.1f)
        {
            Tocar(andar);
            Passear();
            transform.position += caminho.normalized * velocidade * Time.deltaTime;
        }
        else
        {
            Tocar(atacar);
            if (Time.time >= proximoAtaque)
            {
                proximoAtaque = Time.time + 1.2f;
                Sons.Tocar(Sons.Ataque, transform.position + Vector3.up * 1.2f, 0.8f, transform);
                jogo.DanoNoJogador(dano);
            }
        }
    }

    void OnDestroy()
    {
        if (grafo.IsValid()) grafo.Destroy();
    }
}
