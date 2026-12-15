using UnityEngine;

// Carrega os modelos das armas (pacote do Amaraha).
public static class Modelos
{
    // Devolve a arma apontando para a frente, ou null se o modelo nao existir.
    public static GameObject Arma(string nome, float comprimento, Transform pai)
    {
        GameObject pacote = Resources.Load<GameObject>("Armas/Weapons");
        if (pacote == null) return null;
        Transform original = pacote.transform.Find(nome);
        if (original == null || original.GetComponent<MeshFilter>() == null) return null;

        GameObject suporte = new GameObject(nome);
        suporte.transform.SetParent(pai, false);
        GameObject arma = Object.Instantiate(original.gameObject, suporte.transform, false);
        arma.transform.localPosition = Vector3.zero;

        // No modelo original o cano aponta para -X e o topo da arma para +Z.
        Vector3 cano = suporte.transform.InverseTransformDirection(arma.transform.TransformDirection(Vector3.left));
        Vector3 cima = suporte.transform.InverseTransformDirection(arma.transform.TransformDirection(Vector3.forward));
        arma.transform.localRotation = Quaternion.Inverse(Quaternion.LookRotation(cano, cima)) * arma.transform.localRotation;

        Vector3 tamanho = Vector3.Scale(arma.GetComponent<MeshFilter>().sharedMesh.bounds.size, arma.transform.lossyScale);
        float maior = Mathf.Max(Mathf.Abs(tamanho.x), Mathf.Abs(tamanho.y), Mathf.Abs(tamanho.z));
        arma.transform.localScale *= comprimento / maior;

        Renderer desenho = arma.GetComponent<Renderer>();
        arma.transform.position += suporte.transform.position - desenho.bounds.center;

        Texture2D paleta = Resources.Load<Texture2D>("Armas/ImphenziaPalette01-256-Gradient");
        Cenario.Pintar(arma, Color.white);
        desenho.material.mainTexture = paleta;
        return suporte;
    }
}
