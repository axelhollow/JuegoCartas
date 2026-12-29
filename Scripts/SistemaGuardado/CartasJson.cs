using System;

[Serializable]
public class JsonCarta
{
    public string prefabName;
    public float posX, posY, posZ;
    // One-based indices into listaCartas. Zero means no relationship (including old saves).
    public int parent, input, mate;
    public bool sick;
    public string process, result;
    public float elapsed;
}
