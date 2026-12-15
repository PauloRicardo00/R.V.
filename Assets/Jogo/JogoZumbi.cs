using System.Collections.Generic;
using UnityEngine;

// Controla o jogo: as 5 ondas, os corredores, tiro, itens, vida e textos.
// Ele se cria sozinho quando o app abre, sem precisar montar nada na cena.
public class JogoZumbi : MonoBehaviour
{
    enum Fase { Inicio, Lutando, Avancar, Fim }

    public bool Acabou { get { return fase == Fase.Fim; } }
    public Vector3 PosicaoJogador { get { return jogador.transform.position; } }

    Jogador jogador;
    Estagio[] estagios;
    Estagio atual;
    Fase fase = Fase.Inicio;
    readonly List<Zumbi> zumbis = new List<Zumbi>();

    int vida = 100;
    int onda;
    int faltamNascer;
    float proximoNascimento;
    float pausa;

    Item.Tipo? arma;
    int municao;
    float proximoTiro;
    float fimDaFacada;
    float coice;
    float fimDoClarao;
    string armaNaTela;
    GameObject modeloNaMao;
    static readonly Vector3 LugarDaArma = new Vector3(0.22f, -0.2f, 0.5f);

    TextMesh painel;
    TextMesh aviso;
    Transform mira;
    Renderer miraRenderer;
    LineRenderer rastro;
    Light clarao;
    Light lanterna;
    Light lanternaAberta;
    GameObject botaoFim;
    float proximoBarulho = 8f;
    float proximaBatida;
    static bool comecarDireto;           // verdadeiro depois de apertar RECOMECAR
    GameObject faisca;
    AudioSource som;
    GameObject botaoIniciar;
    GameObject circulo;
    float tempoAviso;
    float olhandoAlvo;
    float tempoFim;
    float tremor;
    int passosFaltam;
    float proximoPassoJogador;
    AudioSource[] faixas;                // 0 menu, 1 tiroteio, 2 entre ondas
    AudioSource drone;
    const float VolumeMusica = 0.4f;
    Transform barraVida, barraMunicao;
    TextMesh textoMunicao, textoVida;
    bool vidaBaixa;
    const float LarguraBarra = 0.38f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Iniciar()
    {
        comecarDireto = false;
        foreach (Camera camera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
            camera.gameObject.SetActive(false);
        new GameObject("JogoZumbi").AddComponent<JogoZumbi>();
    }

    void Start()
    {
        estagios = Cenario.Montar(transform);
        atual = estagios[0];
        MostrarSo(0);
        Cenario.Ambiente(0);

        jogador = Jogador.Criar();
        jogador.transform.SetParent(transform, false);
        jogador.Cabeca.backgroundColor = Cenario.Nevoa(0);
        jogador.transform.position = new Vector3(0, 0, atual.Jogador);

        Transform cabeca = jogador.Cabeca.transform;
        // O HUD fica colado na camera (a 0,8 m, na metade do tamanho): assim nenhuma parede ou zumbi passa na frente dele.
        GameObject hudObj = new GameObject("HUD");
        hudObj.transform.SetParent(cabeca, false);
        hudObj.transform.localPosition = new Vector3(0, 0, 0.8f);
        hudObj.transform.localScale = Vector3.one * 0.5f;
        Transform hud = hudObj.transform;
        painel = CriarTexto(hud, new Vector3(0, 0.55f, 0), 0.005f);
        barraVida = CriarBarra(hud, new Vector3(-1.0f, -0.55f, 0), new Color(0.2f, 0.85f, 0.25f));
        barraMunicao = CriarBarra(hud, new Vector3(0.62f, -0.55f, 0), new Color(0.9f, 0.9f, 0.9f));
        textoMunicao = CriarTexto(hud, new Vector3(0.62f + LarguraBarra / 2f, -0.6f, 0), 0.0042f);
        textoVida = CriarTexto(hud, new Vector3(-1.0f + LarguraBarra / 2f, -0.6f, 0), 0.0042f);
        aviso = CriarTexto(hud, new Vector3(0, 0.3f, 0.4f), 0.014f);

        GameObject bolinha = Cenario.Forma(PrimitiveType.Sphere, cabeca, new Vector3(0, 0, 1.5f), Vector3.one * 0.02f, Color.white);
        Cenario.Brilhar(bolinha, Color.white);
        mira = bolinha.transform;
        miraRenderer = bolinha.GetComponent<Renderer>();

        // O rastro do tiro precisa de um objeto proprio (um Renderer por objeto).
        GameObject linha = new GameObject("Rastro");
        linha.transform.SetParent(transform, false);
        rastro = linha.AddComponent<LineRenderer>();
        rastro.material = miraRenderer.material;
        rastro.material.color = new Color(1f, 0.85f, 0.4f);
        rastro.startWidth = 0.012f;
        rastro.endWidth = 0.004f;
        rastro.enabled = false;

        CriarLanterna(cabeca);
        CriarClarao(cabeca);
        som = jogador.Cabeca.gameObject.AddComponent<AudioSource>();

        GameObject poeira = new GameObject("Poeira");
        poeira.transform.SetParent(transform, false);
        poeira.AddComponent<Poeira>().Preparar(jogador.transform);

        AudioSource fundo = gameObject.AddComponent<AudioSource>();
        fundo.clip = Sons.Fundo;
        fundo.loop = true;
        fundo.volume = 0.25f;
        fundo.Play();
        drone = fundo;
        CriarMusicas();

        // O botao fica de lado (30 graus para a esquerda), nao bem na frente.
        Vector3 ladoBotao = Quaternion.Euler(0, -30f, 0) * Vector3.forward;
        botaoIniciar = CriarBotao("COMEÇAR", new Vector3(0, 1.6f, atual.Jogador) + ladoBotao * 2.4f, ladoBotao);
        painel.text = "Olhe para COMEÇAR";

        if (comecarDireto)
        {
            botaoIniciar.SetActive(false);
            ProximaOnda();
        }
    }

    // Tres musicas que se revezam, com troca suave (fade) de uma para outra.
    // Arquivos em Resources/Sons: musica_menu, musica_tiroteio, musica_calma.
    void CriarMusicas()
    {
        string[] nomes = { "musica_inicio", "musica_tiroteio", "musica_calma" };
        faixas = new AudioSource[nomes.Length];
        for (int i = 0; i < nomes.Length; i++)
        {
            faixas[i] = gameObject.AddComponent<AudioSource>();
            // Se a musica da fase nao existir, usa a padrao (musica_padrao).
            faixas[i].clip = Sons.Real(nomes[i]);
            if (faixas[i].clip == null) faixas[i].clip = Sons.Real("musica_padrao");
            faixas[i].loop = true;
            faixas[i].volume = 0;
            if (faixas[i].clip != null) faixas[i].Play();
        }
    }

    // Menu e tela de recomecar: musica 0. Luta: 1. Onda vencida ate ir para a proxima: 2.
    void AtualizarMusica()
    {
        int alvo = fase == Fase.Lutando ? 1 : fase == Fase.Avancar ? 2 : 0;
        bool temMusica = false;
        for (int i = 0; i < faixas.Length; i++)
        {
            if (faixas[i].clip == null) continue;
            temMusica = true;
            faixas[i].volume = Mathf.MoveTowards(faixas[i].volume, i == alvo ? VolumeMusica : 0f, VolumeMusica * Time.deltaTime / 2f);
        }
        // O zumbido fica mais baixo quando ha musica tocando.
        drone.volume = temMusica ? 0.1f : 0.25f;
    }

    // Botao vermelho que se aperta olhando para ele.
    GameObject CriarBotao(string texto, Vector3 onde, Vector3 frente)
    {
        GameObject botao = new GameObject(texto);
        botao.transform.SetParent(transform, false);
        botao.transform.position = onde;
        botao.transform.rotation = Quaternion.LookRotation(frente);
        Cenario.Brilhar(Cenario.Forma(PrimitiveType.Cube, botao.transform, Vector3.zero, new Vector3(1.3f, 0.45f, 0.05f), Color.white), new Color(0.55f, 0.08f, 0.08f));
        CriarTexto(botao.transform, new Vector3(0, 0, -0.06f), 0.02f).text = texto;
        return botao;
    }

    // A lanterna fica presa na cabeca, como uma lanterna de capacete: um foco forte e uma luz aberta em volta.
    // Ela fica deslocada para o lado para nao estourar a arma de branco.
    void CriarLanterna(Transform cabeca)
    {
        lanterna = CriarFoco(cabeca, "Lanterna", 36f, 12f);
        // So o foco forte faz sombra (a luz aberta nao), para nao pesar no celular.
        lanterna.shadows = LightShadows.Hard;
        lanterna.shadowStrength = 0.9f;
        lanternaAberta = CriarFoco(cabeca, "Lanterna aberta", 68f, 30f);
    }

    Light CriarFoco(Transform cabeca, string nome, float abertura, float centro)
    {
        GameObject obj = new GameObject(nome);
        obj.transform.SetParent(cabeca, false);
        Vector3 lugar = new Vector3(-0.3f, 0.15f, 0);
        obj.transform.localPosition = lugar;
        obj.transform.localRotation = Quaternion.LookRotation(new Vector3(0, 0, 6f) - lugar);
        Light luz = obj.AddComponent<Light>();
        luz.type = LightType.Spot;
        luz.color = new Color(1f, 0.95f, 0.82f);
        luz.intensity = 10f;
        luz.range = 22f;
        luz.spotAngle = abertura;
        luz.innerSpotAngle = centro;
        return luz;
    }

    // Regula a forca pela distancia do que esta na frente: perto nao estoura, longe ainda alcanca.
    void AjustarLanterna()
    {
        Vector3 de = jogador.Cabeca.transform.position;
        Vector3 para = jogador.Cabeca.transform.forward;
        float distancia = 10f;
        if (Mathf.Abs(para.x) > 0.01f) distancia = Mathf.Min(distancia, (1.9f - Mathf.Sign(para.x) * de.x) / Mathf.Abs(para.x));
        if (para.y < -0.01f) distancia = Mathf.Min(distancia, de.y / -para.y);
        if (para.y > 0.01f) distancia = Mathf.Min(distancia, (3f - de.y) / para.y);

        float frente;
        foreach (Zumbi zumbi in zumbis)
            if (NaMira(new Ray(de, para), zumbi.Centro, 0.8f, out frente)) distancia = Mathf.Min(distancia, frente);

        float forca = Mathf.Clamp(3f + distancia * distancia * 0.7f, 4f, 40f);
        // Falha rapida de vez em quando, para dar tensao.
        if (Mathf.PerlinNoise(Time.time * 0.7f, 3.3f) > 0.78f) forca *= Mathf.PerlinNoise(Time.time * 25f, 0f) + 0.2f;
        lanterna.intensity = Mathf.MoveTowards(lanterna.intensity, forca, 90f * Time.deltaTime);
        lanternaAberta.intensity = lanterna.intensity * 0.3f;
    }

    void CriarClarao(Transform cabeca)
    {
        // A mesma luz ilumina de leve a arma e vira o clarao na hora do tiro.
        GameObject obj = new GameObject("Clarao");
        obj.transform.SetParent(cabeca, false);
        clarao = obj.AddComponent<Light>();
        clarao.type = LightType.Point;

        faisca = new GameObject("Faisca");
        faisca.transform.SetParent(cabeca, false);
        faisca.transform.localPosition = new Vector3(0.2f, -0.12f, 0.9f);
        for (int i = 0; i < 2; i++)
        {
            GameObject raio = Cenario.Forma(PrimitiveType.Cube, faisca.transform, Vector3.zero, new Vector3(0.09f, 0.018f, 0.018f), Color.white);
            Cenario.Brilhar(raio, new Color(1f, 0.85f, 0.3f));
            raio.transform.localRotation = Quaternion.Euler(0, 0, 45 + i * 90);
        }
        faisca.SetActive(false);
    }

    // Barra que enche da esquerda para a direita. Devolve a parte que cresce.
    Transform CriarBarra(Transform pai, Vector3 centro, Color cor)
    {
        GameObject fundo = Cenario.Forma(PrimitiveType.Cube, pai, centro, new Vector3(LarguraBarra + 0.015f, 0.03f, 0.005f), Color.white);
        Cenario.Brilhar(fundo, new Color(0.08f, 0.08f, 0.08f));
        GameObject parte = Cenario.Forma(PrimitiveType.Cube, pai, centro + new Vector3(0, 0, -0.003f), new Vector3(LarguraBarra, 0.02f, 0.005f), Color.white);
        Cenario.Brilhar(parte, cor);
        return parte.transform;
    }

    static void Encher(Transform barra, float parte)
    {
        parte = Mathf.Clamp01(parte);
        float centro = barra.localPosition.x;
        Vector3 tamanho = barra.localScale;
        // A barra encolhe para a esquerda: guarda o canto esquerdo fixo.
        float esquerda = centro - tamanho.x / 2f;
        tamanho.x = Mathf.Max(0.001f, LarguraBarra * parte);
        barra.localScale = tamanho;
        Vector3 p = barra.localPosition;
        p.x = esquerda + tamanho.x / 2f;
        barra.localPosition = p;
    }

    TextMesh CriarTexto(Transform pai, Vector3 posicao, float tamanho)
    {
        GameObject obj = new GameObject("Texto");
        obj.transform.SetParent(pai, false);
        obj.transform.localPosition = posicao;
        TextMesh texto = obj.AddComponent<TextMesh>();
        Font fonte = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        texto.font = fonte;
        obj.GetComponent<MeshRenderer>().material = fonte.material;
        texto.fontSize = 64;
        texto.characterSize = tamanho;
        texto.anchor = TextAnchor.MiddleCenter;
        texto.alignment = TextAlignment.Center;
        return texto;
    }

    void Avisar(string mensagem, float segundos)
    {
        aviso.text = mensagem;
        tempoAviso = segundos;
    }

    // Só o corredor atual fica ligado, para o celular nao pesar.
    void MostrarSo(int indice)
    {
        for (int i = 0; i < estagios.Length; i++) estagios[i].raiz.SetActive(i == indice);
    }

    // Cada onda tem mais zumbis, mais rapidos e mais resistentes.
    void ProximaOnda()
    {
        onda++;
        fase = Fase.Lutando;
        faltamNascer = 1 + onda * 3;
        pausa = 3f;
        Avisar("Onda " + onda + "\n" + Cenario.Nomes[onda - 1], 3f);
    }

    void Update()
    {
        AtualizarMusica();
        AnimarArma();
        PiscarLuzes();
        AjustarLanterna();

        if (fase == Fase.Fim)
        {
            EsperarRecomeco();
            return;
        }
        SonsDeFundo();
        PassosDoJogador();

        tempoAviso -= Time.deltaTime;
        if (tempoAviso <= 0) aviso.text = "";

        if (fase == Fase.Lutando) NascerZumbis();
        AbrirPortao();
        Olhar();

        if (Time.time > proximoTiro - 0.05f || Time.time > fimDoClarao) rastro.enabled = false;

        if (Time.time >= fimDaFacada)
            MostrarArma(arma == null ? "Pistol" : arma == Item.Tipo.Rifle ? "Gun-AK47" : arma == Item.Tipo.Escopeta ? "ShotGun" : "Sniper");

        if (fase == Fase.Inicio) return;
        painel.text = "Onda " + onda + "/" + Cenario.Total;
        Encher(barraVida, vida / 100f);
        Encher(barraMunicao, arma == null ? 1f : municao / (float)MunicaoMaxima(arma.Value));
        textoMunicao.text = arma == null ? "PISTOLA  ∞" : arma.ToString().ToUpper() + "  " + municao;
        textoVida.text = "VIDA  " + vida;
        // A barra de vida fica vermelha quando esta baixa.
        if ((vida <= 35) != vidaBaixa)
        {
            vidaBaixa = vida <= 35;
            barraVida.GetComponent<Renderer>().material.color = vidaBaixa ? new Color(0.95f, 0.15f, 0.1f) : new Color(0.2f, 0.85f, 0.25f);
        }
        Tremer();
    }

    // Cada corredor tem a lampada falhando de um jeito.
    void PiscarLuzes()
    {
        int numero = Mathf.Max(0, onda - 1);
        float t = Time.time;
        float nivel = 1f;
        if (numero == 0) nivel = Mathf.PerlinNoise(t * 1.3f, 0f) > 0.7f ? Mathf.PerlinNoise(t * 20f, 1f) : 1f;
        if (numero == 1) nivel = Mathf.PerlinNoise(t * 2f, 0f) > 0.6f ? Mathf.PerlinNoise(t * 18f, 1f) : 1f;
        if (numero == 2) nivel = Mathf.PerlinNoise(t * 0.8f, 0f) > 0.65f ? Mathf.PerlinNoise(t * 14f, 1f) * 2f : 0f;
        if (numero == 3) nivel = Mathf.PerlinNoise(t * 9f, 0f) * 1.6f;
        if (numero == 4) nivel = 0.25f + Mathf.PingPong(t * 1.2f, 1f);

        atual.lampada.intensity = atual.forca * nivel * Cenario.Brilho;
        float brilho = Mathf.Clamp01(nivel);
        atual.vidro.material.color = new Color(atual.cor.r * brilho, atual.cor.g * brilho, atual.cor.b * brilho);
    }

    // Quatro passos quando o jogador vai para o proximo corredor.
    void PassosDoJogador()
    {
        if (passosFaltam <= 0) return;
        proximoPassoJogador -= Time.deltaTime;
        if (proximoPassoJogador > 0) return;
        proximoPassoJogador = 0.5f;
        passosFaltam--;
        AudioClip passo = Sons.Passo("medio");
        if (passo != null) som.PlayOneShot(passo, 0.5f);
    }

    // Barulhos ao longe e o coracao quando a vida esta baixa.
    void SonsDeFundo()
    {
        if (fase == Fase.Inicio) return;

        proximoBarulho -= Time.deltaTime;
        if (proximoBarulho <= 0)
        {
            proximoBarulho = Random.Range(6f, 13f);
            Vector3 longe = jogador.transform.position + new Vector3(Random.Range(-6f, 6f), 1.5f, Random.Range(-12f, 12f));
            Sons.Tocar(Random.value < 0.5f ? Sons.Porta : Sons.Grunhido, longe, 0.35f);
        }

        if (vida <= 35 && Time.time >= proximaBatida)
        {
            proximaBatida = Time.time + 0.5f + vida * 0.015f;
            som.PlayOneShot(Sons.Batida, 0.9f);
        }
    }

    void AbrirPortao()
    {
        if (fase != Fase.Avancar) return;
        Transform portao = atual.portao.transform;
        Vector3 posicao = portao.localPosition;
        posicao.y = Mathf.MoveTowards(posicao.y, 3.2f, 2.5f * Time.deltaTime);
        portao.localPosition = posicao;
    }

    void NascerZumbis()
    {
        if (pausa > 0)
        {
            pausa -= Time.deltaTime;
            return;
        }
        if (faltamNascer <= 0 || Time.time < proximoNascimento) return;

        faltamNascer--;
        proximoNascimento = Time.time + 2.4f - onda * 0.25f;
        bool chefe = onda == Cenario.Total && faltamNascer == 0;

        // Onda 1: so de frente. Onda 2: frente e portas. Da 3 em diante: tambem por tras.
        float sorte = Random.value;
        bool porTras = onda >= 3 && !chefe && sorte < 0.25f;
        bool pelaPorta = onda >= 2 && !chefe && !porTras && sorte > 0.6f;

        List<Vector3> portas = atual.portas.FindAll(p => onda >= 3 || p.z > atual.Jogador);
        if (portas.Count == 0) pelaPorta = false;

        Vector3 onde;
        Vector3? saida = null;
        if (pelaPorta)
        {
            Vector3 porta = portas[Random.Range(0, portas.Count)];
            onde = new Vector3(porta.x * 2.5f, 0, porta.z);
            saida = new Vector3(porta.x * 1.1f, 0, porta.z);
        }
        else
        {
            float z = porTras ? atual.inicio + 0.6f : atual.inicio + Cenario.Comprimento - 0.8f;
            onde = new Vector3(Random.Range(-1f, 1f), 0, z);
        }

        GameObject obj = new GameObject("Zumbi");
        obj.transform.SetParent(transform, false);
        obj.transform.position = onde;
        Zumbi zumbi = obj.AddComponent<Zumbi>();
        zumbi.Preparar(this, chefe ? 30 : 2 + onda, chefe ? 0.8f : 0.75f + onda * 0.15f, chefe);
        if (saida.HasValue) zumbi.SairPor(saida.Value);
        zumbis.Add(zumbi);

        // Som vindo do lugar onde o zumbi apareceu.
        Sons.Tocar(pelaPorta ? Sons.Porta : chefe ? Sons.Chefe : Sons.Nasce, onde + Vector3.up * 1.5f, chefe ? 1f : 0.6f, zumbi.transform);
        if (porTras) Avisar("Atrás de você!", 1.8f);
        if (chefe) Avisar("O grandão chegou!", 2.5f);
    }

    // Distancia entre um ponto e a linha do olhar (quanto menor, mais na mira).
    static bool NaMira(Ray olhar, Vector3 alvo, float raio, out float distancia)
    {
        distancia = Vector3.Dot(alvo - olhar.origin, olhar.direction);
        if (distancia <= 0) return false;
        return Vector3.Distance(olhar.GetPoint(distancia), alvo) < raio;
    }

    void Olhar()
    {
        Transform cabeca = jogador.Cabeca.transform;
        Ray olhar = new Ray(cabeca.position, cabeca.forward);
        float distancia;
        miraRenderer.material.color = Color.white;
        mira.localScale = Vector3.one * 0.02f;

        // Botao de comecar.
        if (fase == Fase.Inicio)
        {
            if (NaMira(olhar, botaoIniciar.transform.position, 0.6f, out distancia))
            {
                if (Carregar(1.2f))
                {
                    botaoIniciar.SetActive(false);
                    ProximaOnda();
                }
            }
            else olhandoAlvo = 0;
            return;
        }

        // 1) Zumbi na mira: atira sozinho.
        Zumbi alvo = null;
        float menor = float.MaxValue;
        foreach (Zumbi zumbi in zumbis)
        {
            if (Mathf.Abs(zumbi.transform.position.x) > 1.9f) continue; // ainda atras da parede
            if (NaMira(olhar, zumbi.Centro, 0.65f * zumbi.Escala, out distancia) && distancia < menor)
            {
                menor = distancia;
                alvo = zumbi;
            }
        }
        if (alvo != null)
        {
            olhandoAlvo = 0;
            miraRenderer.material.color = Color.red;
            bool cabecada = NaMira(olhar, alvo.Topo, 0.2f * alvo.Escala, out distancia);
            if (Time.time >= proximoTiro) Atirar(alvo, cabecada);
            return;
        }

        // 2) Item na mira: pega depois de meio segundo.
        foreach (Item item in GetComponentsInChildren<Item>())
        {
            if (NaMira(olhar, item.transform.position, 0.5f, out distancia))
            {
                miraRenderer.material.color = Color.yellow;
                item.olhando += Time.deltaTime;
                if (item.olhando > 0.5f || jogador.Gatilho()) Pegar(item);
                return;
            }
        }

        // 3) Circulo do proximo corredor.
        if (fase == Fase.Avancar && NaMira(olhar, circulo.transform.position + Vector3.up * 0.7f, 1.1f, out distancia))
        {
            miraRenderer.material.color = Color.cyan;
            if (Carregar(1f)) Avancar();
            return;
        }
        olhandoAlvo = 0;
    }

    // Conta o tempo olhando para um botao; a mira cresce enquanto isso.
    bool Carregar(float segundos)
    {
        olhandoAlvo += Time.deltaTime;
        mira.localScale = Vector3.one * (0.02f + olhandoAlvo * 0.03f);
        if (olhandoAlvo < segundos && !jogador.Gatilho()) return false;
        olhandoAlvo = 0;
        return true;
    }

    void Atirar(Zumbi alvo, bool cabecada)
    {
        // Zumbi colado: usa a faca, que nao gasta municao.
        if (Vector3.Distance(alvo.transform.position, jogador.transform.position) < 1.6f)
        {
            som.PlayOneShot(Sons.Faca, 0.8f);
            proximoTiro = Time.time + 0.45f;
            fimDaFacada = Time.time + 0.45f;
            MostrarArma("Knife");
            coice = 1f;
            Particula.Espirrar(transform, alvo.Centro, 5);
            alvo.LevarDano(4);
            return;
        }

        int dano = 1;
        float intervalo = 0.5f;
        if (arma == Item.Tipo.Rifle) intervalo = 0.18f;
        if (arma == Item.Tipo.Escopeta) { dano = 5; intervalo = 0.8f; }
        if (arma == Item.Tipo.Sniper) { dano = 12; intervalo = 1.2f; }
        if (cabecada)
        {
            dano *= 3;
            if (aviso.text == "") Avisar("Na cabeça!", 0.4f);
        }

        proximoTiro = Time.time + intervalo;
        coice = 1f;
        fimDoClarao = Time.time + 0.07f;
        string nomeDoTiro = arma == null ? "pistola" : arma == Item.Tipo.Rifle ? "ak" : arma == Item.Tipo.Escopeta ? "escopeta" : "sniper";
        som.PlayOneShot(Sons.TiroDa(nomeDoTiro), nomeDoTiro == "ak" ? 1f : 0.75f);

        Vector3 acerto = cabecada ? alvo.Topo : alvo.Centro;
        rastro.enabled = true;
        rastro.SetPosition(0, faisca.transform.position);
        rastro.SetPosition(1, acerto);
        Particula.Espirrar(transform, acerto, cabecada ? 9 : 4);
        alvo.LevarDano(dano);

        if (arma != null && --municao <= 0) arma = null;
    }

    // Coice da arma, golpe da faca e clarao do tiro.
    void AnimarArma()
    {
        bool aceso = Time.time < fimDoClarao;
        clarao.transform.localPosition = aceso ? faisca.transform.localPosition : new Vector3(-0.02f, 0.03f, 0.3f);
        clarao.color = aceso ? new Color(1f, 0.7f, 0.3f) : new Color(0.8f, 0.82f, 0.9f);
        clarao.intensity = aceso ? 4f : 0.14f;
        clarao.range = aceso ? 7f : 1.1f;
        faisca.SetActive(aceso);

        coice = Mathf.MoveTowards(coice, 0, 5f * Time.deltaTime);
        if (modeloNaMao == null) return;
        if (armaNaTela == "Knife")
        {
            modeloNaMao.transform.localPosition = LugarDaArma + new Vector3(-0.12f, 0.05f, 0.18f) * coice;
            modeloNaMao.transform.localRotation = Quaternion.Euler(25f * coice, -40f * coice, 0);
        }
        else
        {
            modeloNaMao.transform.localPosition = LugarDaArma + new Vector3(0, 0.02f, -0.09f) * coice;
            modeloNaMao.transform.localRotation = Quaternion.Euler(-14f * coice, 0, 0);
        }
    }

    // Troca o modelo da arma que aparece na mao.
    void MostrarArma(string nome)
    {
        if (nome == armaNaTela) return;
        armaNaTela = nome;
        if (modeloNaMao != null) Destroy(modeloNaMao);
        float comprimento = nome == "Pistol" || nome == "Knife" ? 0.22f : 0.5f;
        modeloNaMao = Modelos.Arma(nome, comprimento, jogador.Cabeca.transform);
        if (modeloNaMao != null) modeloNaMao.transform.localPosition = LugarDaArma;
    }

    static int MunicaoMaxima(Item.Tipo tipo)
    {
        return tipo == Item.Tipo.Rifle ? 60 : tipo == Item.Tipo.Escopeta ? 15 : 8;
    }

    // A tela treme um pouco quando o jogador leva dano.
    void Tremer()
    {
        tremor = Mathf.MoveTowards(tremor, 0, Time.deltaTime);
        Vector3 base_ = new Vector3(0, 1.6f, 0);
        jogador.Cabeca.transform.localPosition = base_ + new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0) * 0.05f * tremor;
    }

    void Pegar(Item item)
    {
        if (item.tipo == Item.Tipo.KitMedico)
        {
            vida = Mathf.Min(100, vida + 35);
            Avisar("Kit médico +35", 1.5f);
        }
        else
        {
            arma = item.tipo;
            // Mesma arma: soma a municao. Arma nova: troca.
            int nova = item.tipo == Item.Tipo.Rifle ? 30 : item.tipo == Item.Tipo.Escopeta ? 8 : 4;
            if (arma == item.tipo) municao = Mathf.Min(MunicaoMaxima(item.tipo), municao + nova);
            else municao = nova * 2 > MunicaoMaxima(item.tipo) ? MunicaoMaxima(item.tipo) : nova * 2;
            Avisar("Pegou: " + item.tipo, 1.5f);
        }
        item.gameObject.SetActive(false);
        Destroy(item.gameObject);
    }

    public void ZumbiMorreu(Zumbi zumbi)
    {
        zumbis.Remove(zumbi);
        zumbi.Morrer();
        Sons.Tocar(Sons.Morte, zumbi.transform.position + Vector3.up * 1.2f, 0.8f, zumbi.transform);

        // 35% de chance de cair um item (sempre dentro do corredor).
        if (Random.value < 0.35f)
        {
            GameObject obj = new GameObject("Item");
            obj.transform.SetParent(transform, false);
            Vector3 onde = zumbi.transform.position + Vector3.up * 0.8f;
            onde.x = Mathf.Clamp(onde.x, -1.4f, 1.4f);
            obj.transform.position = onde;
            obj.AddComponent<Item>().Preparar((Item.Tipo)Random.Range(0, 4));
        }

        if (faltamNascer == 0 && zumbis.Count == 0)
        {
            if (onda >= Cenario.Total) Terminar("VOCÊ SOBREVIVEU!");
            else LiberarPassagem();
        }
    }

    // Abre o portao e mostra o circulo do proximo corredor.
    void LiberarPassagem()
    {
        fase = Fase.Avancar;
        Estagio proximo = estagios[onda];
        proximo.raiz.SetActive(true);
        som.PlayOneShot(Sons.Porta);

        circulo = Cenario.Forma(PrimitiveType.Cylinder, transform, new Vector3(0, 0.03f, proximo.Jogador), new Vector3(1.2f, 0.02f, 1.2f), Color.white);
        Cenario.Brilhar(circulo, new Color(0.1f, 0.7f, 1f));
        Avisar("Onda vencida!\nOlhe o círculo azul", 4f);
    }

    void Avancar()
    {
        Destroy(circulo);
        foreach (Item item in GetComponentsInChildren<Item>()) Destroy(item.gameObject);

        // O portao por onde passou fecha atras de voce.
        Vector3 fechado = atual.portao.transform.localPosition;
        fechado.y = 0;
        atual.portao.transform.localPosition = fechado;

        atual = estagios[onda];
        MostrarSo(onda);
        atual.raiz.SetActive(true);
        // Mantem o portao de tras visivel.
        estagios[onda - 1].portao.transform.SetParent(atual.raiz.transform, true);
        Cenario.Ambiente(onda);
        jogador.transform.position = new Vector3(0, 0, atual.Jogador);
        jogador.Cabeca.backgroundColor = Cenario.Nevoa(onda);
        passosFaltam = 4;
        proximoPassoJogador = 0;
        ProximaOnda();
    }

    public void DanoNoJogador(int dano)
    {
        if (Acabou) return;
        vida = Mathf.Max(0, vida - dano);
        som.PlayOneShot(Sons.Dor);
        Avisar("Ai!", 0.4f);
        tremor = 0.5f;
        if (vida == 0) Terminar("Você morreu");
    }

    void Terminar(string mensagem)
    {
        fase = Fase.Fim;
        tempoFim = 0;
        olhandoAlvo = 0;
        rastro.enabled = false;
        fimDoClarao = 0;
        aviso.text = mensagem;
        painel.text = "Olhe para RECOMEÇAR";

        // Tira os zumbis da frente para o botao aparecer.
        foreach (Zumbi zumbi in zumbis) Destroy(zumbi.gameObject);
        zumbis.Clear();

        // O botao aparece para onde o jogador esta olhando.
        Vector3 frente = jogador.Cabeca.transform.forward;
        frente.y = 0;
        frente = frente.sqrMagnitude < 0.01f ? Vector3.forward : frente.normalized;
        // Botao fica 45 graus para a esquerda, fora da mira: so aperta quem olha de proposito.
        Vector3 lado = Quaternion.Euler(0, -45f, 0) * frente;
        botaoFim = CriarBotao("RECOMEÇAR", jogador.transform.position + lado * 1.6f + Vector3.up * 1.35f, lado);
    }

    void EsperarRecomeco()
    {
        miraRenderer.material.color = Color.white;
        mira.localScale = Vector3.one * 0.02f;

        // Um segundo de espera para nao apertar sem querer.
        tempoFim += Time.deltaTime;
        if (tempoFim < 1f) return;

        Transform cabeca = jogador.Cabeca.transform;
        float distancia;
        if (NaMira(new Ray(cabeca.position, cabeca.forward), botaoFim.transform.position, 0.5f, out distancia))
        {
            if (Carregar(1.2f)) Reiniciar();
        }
        else olhandoAlvo = 0;
    }

    void Reiniciar()
    {
        comecarDireto = true;
        gameObject.SetActive(false);
        Destroy(gameObject);
        new GameObject("JogoZumbi").AddComponent<JogoZumbi>();
    }
}
