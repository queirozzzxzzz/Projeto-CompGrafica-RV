using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// COLOQUE ESTE ARQUIVO EM: Assets/Editor/MansaoBuilder.cs
// (apague antes a versao antiga do MansaoBuilder, para nao ficar duplicado)
// Precisa tambem de: Assets/Mansao/PortaAutomatica.cs
//
// Menu "Mansao":
//   1 - Construir casa (terreo + porao)
//   2 - Adicionar mobilia (blocos simples)
//   3 - Mover Player para o Hall
//   4 - Apagar tudo e reativar o chao antigo
//
// Coordenadas (1 unidade = 1 metro): X = esquerda/direita, Z = frente/fundo, Y = altura.
// A casa ocupa X de -10 a 10 e Z de -10 a 10. A fachada fica no lado Z = -10.
// O porao fica ABAIXO do chao (Y = -3), atras da casa (Z de 6 a 19).
public static class MansaoBuilder
{
    // ---------- Medidas (pode ajustar) ----------
    const float WALL_H = 3f;       // altura das paredes
    const float T = 0.2f;          // espessura das paredes
    const float DOOR_W = 1.4f;     // largura dos vaos de porta
    const float DOOR_H = 2.2f;     // altura dos vaos de porta
    const float SLAB_T = 0.2f;     // espessura dos pisos

    // true  = Porta Principal e Portao da Garagem ficam FECHADOS (o Player nao sai para o quintal)
    // false = a Porta Principal desliza como as outras e o portao fica aberto
    const bool LOCK_EXITS = true;

    // Escada do porao
    const float BASEMENT_Y = -3f;  // altura do piso do porao
    const int STEP_COUNT = 14;     // degraus
    const float STEP_RISE = 0.2f;  // altura de cada degrau
    const float STEP_RUN = 0.25f;  // profundidade de cada degrau
    const float STAIR_Z0 = 6.4f;   // onde a escada comeca (logo depois da Porta 5)

    // Porao provisorio (ajuste quando souber o puzzle)
    const float ROOM_X0 = -6f, ROOM_X1 = 4f;    // largura 10 m
    const float ROOM_Z0 = 11f, ROOM_Z1 = 19f;   // profundidade 8 m
    const int LEVER_COUNT = 5;                  // alavancas provisorias no chao

    // ================== MENU 1: ESTRUTURA ==================
    [MenuItem("Mansao/1 - Construir casa (terreo + porao)")]
    public static void BuildHouse()
    {
        DestroyIfExists("Mansao_Terreo"); // versao antiga da fase 1
        DestroyIfExists("Mansao");

        GameObject root = new GameObject("Mansao");
        Undo.RegisterCreatedObjectUndo(root, "Construir casa");

        // O chao antigo e um Plane sem buraco para a escada: sai de cena.
        GameObject chao = FindByName("Chao_Principal");
        if (chao != null && chao.activeSelf)
        {
            Undo.RecordObject(chao, "Desativar chao antigo");
            chao.SetActive(false);
        }

        BuildFloors(Group(root, "Pisos"));
        BuildGroundWalls(Group(root, "Paredes_Terreo"));
        BuildBasement(Group(root, "Porao"));

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = root;
        Debug.Log("Mansao: casa e porao criados. Use Ctrl+Z para desfazer.");
    }

    static void BuildFloors(GameObject g)
    {
        // Terreno 40 x 40 com um buraco para a escada do porao
        float hx0 = -2.9f, hx1 = 0.9f;
        float hz0 = STAIR_Z0, hz1 = STAIR_Z0 + STEP_COUNT * STEP_RUN; // buraco cobre a escada INTEIRA (sem laje sobre a cabeca)
        Slab(g, "Terreno_Oeste", -20f, hx0, -20f, 20f, 0f);
        Slab(g, "Terreno_Leste", hx1, 20f, -20f, 20f, 0f);
        Slab(g, "Terreno_Frente", hx0, hx1, -20f, hz0, 0f);
        Slab(g, "Terreno_Fundo", hx0, hx1, hz1, 20f, 0f);

        // Pisos do porao
        Slab(g, "Piso_Poco", -3.1f, 1.1f, 6f, 11.1f, BASEMENT_Y);
        Slab(g, "Piso_Porao", ROOM_X0 - 0.1f, ROOM_X1 + 0.1f, ROOM_Z0 - 0.1f, ROOM_Z1 + 0.1f, BASEMENT_Y);
    }

    static void BuildGroundWalls(GameObject g)
    {
        // ----- Paredes externas -----
        // Fachada: Porta Principal no Hall e Portao da Garagem (5 m x 2,6 m)
        Wall(g, "Ext_Sul", true, -10f, -10.1f, 10.1f, 0f,
            (-4f, DOOR_W, DOOR_H, !LOCK_EXITS),
            (5.5f, 5f, 2.6f, false));
        if (LOCK_EXITS)
        {
            ClosedDoor(g, "Porta_Principal_Fechada", -4f, DOOR_W, DOOR_H);
            ClosedDoor(g, "Portao_Garagem_Fechado", 5.5f, 5f, 2.6f);
        }
        Wall(g, "Ext_Norte", true, 10f, -10.1f, 10.1f, 0f);
        Wall(g, "Ext_Oeste", false, -10f, -10.1f, 10.1f, 0f);
        Wall(g, "Ext_Leste", false, 10f, -10.1f, 10.1f, 0f);

        // ----- Paredes internas -----
        // Hall x Escritorio (Porta 1)
        Wall(g, "Int_Hall_Escritorio", true, -4f, -10f, -3f, 0f,
            (-6.5f, DOOR_W, DOOR_H, true));
        // Escritorio x Sala de Estar (Porta 2)
        Wall(g, "Int_Escritorio_Sala", true, 2f, -10f, -3f, 0f,
            (-6.5f, DOOR_W, DOOR_H, true));
        // Cozinha x Garagem (Porta 4)
        Wall(g, "Int_Cozinha_Garagem", true, 2f, 1f, 10f, 0f,
            (5.5f, DOOR_W, DOOR_H, true));
        // Lado esquerdo do corredor (sem portas: a Sala so abre pelo Escritorio)
        Wall(g, "Int_Corredor_Oeste", false, -3f, -4f, 10f, 0f);
        // Lado direito do corredor: porta interna da garagem e passagem para a Cozinha
        Wall(g, "Int_Corredor_Leste", false, 1f, -10f, 10f, 0f,
            (-7f, DOOR_W, DOOR_H, true),
            (4f, DOOR_W, DOOR_H, false));
        // Porta 5: antes de descer para o porao (no corredor dos fundos)
        Wall(g, "Int_Porta5_Porao", true, 6f, -3.1f, 1.1f, 0f,
            (-1f, DOOR_W, DOOR_H, true));
    }

    static void BuildBasement(GameObject g)
    {
        // ----- Escada (14 degraus, descendo em direcao ao fundo da casa) -----
        GameObject stairs = Group(g, "Escada");
        for (int i = 1; i <= STEP_COUNT; i++)
        {
            float zStart = STAIR_Z0 + STEP_RUN * (i - 1);
            float topY = -STEP_RISE * i;
            float height = topY - BASEMENT_Y;
            GameObject step = GameObject.CreatePrimitive(PrimitiveType.Cube);
            step.name = "Degrau_" + i;
            step.transform.SetParent(stairs.transform, false);
            step.transform.localPosition = new Vector3(-1f, BASEMENT_Y + height / 2f, zStart + STEP_RUN / 2f);
            step.transform.localScale = new Vector3(3.8f, height, STEP_RUN);
        }

        // ----- Rampa invisivel de colisao sobre os degraus -----
        // O CharacterController do Player desce rampa melhor do que degrau. Os degraus continuam
        // visiveis para o sonar; a rampa so serve para o Player andar (o desenho dela e invisivel).
        float drop = -BASEMENT_Y;                       // 3 m de descida
        float run = drop / (STEP_RISE / STEP_RUN);      // 3,75 m de comprimento horizontal
        float len = Mathf.Sqrt(run * run + drop * drop);
        float angle = Mathf.Atan2(drop, run) * Mathf.Rad2Deg;
        float rad = angle * Mathf.Deg2Rad;
        GameObject ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
        ramp.name = "Rampa_Colisao";
        ramp.transform.SetParent(stairs.transform, false);
        ramp.transform.localScale = new Vector3(3.8f, 0.1f, len);
        ramp.transform.localRotation = Quaternion.Euler(angle, 0f, 0f);
        ramp.transform.localPosition = new Vector3(-1f,
            -drop / 2f - 0.05f * Mathf.Cos(rad),
            STAIR_Z0 + run / 2f - 0.05f * Mathf.Sin(rad));
        Renderer rampRenderer = ramp.GetComponent<Renderer>();
        if (rampRenderer != null) rampRenderer.enabled = false;

        // ----- Paredes subterraneas do poco da escada -----
        Wall(g, "Poco_Oeste", false, -3f, 6f, 11.1f, BASEMENT_Y);
        Wall(g, "Poco_Leste", false, 1f, 6f, 11.1f, BASEMENT_Y);

        // ----- Sala do porao -----
        // Porta 6: no pe da escada, entre o poco e a sala
        Wall(g, "Porao_Sul_Porta6", true, ROOM_Z0, ROOM_X0 - 0.1f, ROOM_X1 + 0.1f, BASEMENT_Y,
            (-1f, DOOR_W, DOOR_H, true));
        Wall(g, "Porao_Oeste", false, ROOM_X0, ROOM_Z0 - 0.1f, ROOM_Z1 + 0.1f, BASEMENT_Y);
        Wall(g, "Porao_Leste", false, ROOM_X1, ROOM_Z0 - 0.1f, ROOM_Z1 + 0.1f, BASEMENT_Y);
        Wall(g, "Porao_Norte", true, ROOM_Z1, ROOM_X0 - 0.1f, ROOM_X1 + 0.1f, BASEMENT_Y);

        // ----- Alavancas provisorias no chao (tipo disjuntor) -----
        GameObject levers = Group(g, "Alavancas_Provisorias");
        float cx = (ROOM_X0 + ROOM_X1) / 2f;
        float cz = (ROOM_Z0 + ROOM_Z1) / 2f + 2f;
        for (int i = 0; i < LEVER_COUNT; i++)
        {
            float x = cx + (i - (LEVER_COUNT - 1) / 2f) * 1.4f;
            GameObject lever = Group(levers, "Alavanca_" + (i + 1));
            Box(lever, "Base", x, cz, 0.4f, 0.12f, 0.8f, BASEMENT_Y);
            GameObject stick = Cyl(lever, "Haste", x, cz, 0.08f, 0.6f, BASEMENT_Y + 0.12f);
            stick.transform.localRotation = Quaternion.Euler(-30f, 0f, 0f);
        }
    }

    // ================== MENU 2: MOBILIA ==================
    [MenuItem("Mansao/2 - Adicionar mobilia (blocos simples)")]
    public static void BuildFurniture()
    {
        DestroyIfExists("Mansao_Mobilia");
        GameObject root = new GameObject("Mansao_Mobilia");
        Undo.RegisterCreatedObjectUndo(root, "Adicionar mobilia");

        // Hall
        GameObject hall = Group(root, "Hall");
        Box(hall, "Banco", -8.5f, -9.2f, 2f, 0.5f, 0.5f);
        Cyl(hall, "Cabideiro", -9.3f, -5f, 0.25f, 1.7f);
        Box(hall, "Aparador", -1f, -9.5f, 1.4f, 0.9f, 0.5f);

        // Escritorio do Avo (puzzle 1)
        GameObject esc = Group(root, "Escritorio");
        Box(esc, "Mesa", -9.4f, -0.5f, 0.9f, 0.75f, 2f);
        Box(esc, "Cadeira", -8.5f, -0.5f, 0.5f, 0.5f, 0.5f);
        Box(esc, "Estante", -9.65f, -3f, 0.4f, 2f, 1.6f);
        Box(esc, "Painel_Cabos", -9.85f, 1f, 0.1f, 1.2f, 1.4f, 0.8f);

        // Sala de Estar da Amal (puzzle 2)
        GameObject sala = Group(root, "Sala_de_Estar");
        Box(sala, "Sofa", -8f, 9.3f, 2.4f, 0.8f, 1f);
        Box(sala, "Mesa_de_Centro", -6.5f, 6.5f, 1.2f, 0.4f, 0.8f);
        Box(sala, "TV_Suporte", -9.5f, 6f, 0.6f, 0.5f, 1.4f);
        Box(sala, "TV_Vintage", -9.5f, 6f, 0.5f, 0.6f, 0.7f, 0.5f);
        Box(sala, "Comoda_Gaveta_Secreta", -4.5f, 9.6f, 1.2f, 0.9f, 0.5f);

        // Cozinha / Dispensa
        GameObject coz = Group(root, "Cozinha");
        Box(coz, "Balcao", 6.5f, 9.5f, 5f, 0.9f, 0.6f);
        Box(coz, "Geladeira", 9.4f, 9.3f, 0.8f, 1.8f, 0.7f);
        Box(coz, "Mesa", 7f, 6f, 1.8f, 0.75f, 1f);
        Cyl(coz, "Banqueta_1", 6.6f, 4.9f, 0.35f, 0.45f);
        Cyl(coz, "Banqueta_2", 7.4f, 4.9f, 0.35f, 0.45f);
        Cyl(coz, "Banqueta_3", 6.6f, 7.1f, 0.35f, 0.45f);
        Cyl(coz, "Banqueta_4", 7.4f, 7.1f, 0.35f, 0.45f);

        // Garagem dupla
        GameObject gar = Group(root, "Garagem");
        Car(gar, "Carro_1", 3.6f, -5f);
        Car(gar, "Carro_2", 7.4f, -5f);
        Box(gar, "Bancada", 9.55f, -1f, 0.6f, 0.9f, 2f);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Mansao: mobilia criada. Use Ctrl+Z para desfazer.");
    }

    // ================== MENU 3 e 4 ==================
    [MenuItem("Mansao/3 - Mover Player para o Hall")]
    public static void MovePlayer()
    {
        GameObject p = GameObject.Find("Player");
        if (p == null)
        {
            Debug.LogWarning("Mansao: objeto 'Player' nao encontrado na cena.");
            return;
        }
        Undo.RecordObject(p.transform, "Mover Player");
        p.transform.position = new Vector3(-4f, 0.1f, -8f);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
    }

    [MenuItem("Mansao/4 - Apagar tudo e reativar o chao antigo")]
    public static void ClearAll()
    {
        DestroyIfExists("Mansao");
        DestroyIfExists("Mansao_Terreo");
        DestroyIfExists("Mansao_Mobilia");
        GameObject chao = FindByName("Chao_Principal");
        if (chao != null && !chao.activeSelf)
        {
            Undo.RecordObject(chao, "Reativar chao antigo");
            chao.SetActive(true);
        }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Mansao: tudo apagado e chao antigo reativado.");
    }

    // ================== AJUDANTES ==================
    static GameObject FindByName(string n)
    {
        foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.name == n && t.gameObject.scene.IsValid()) return t.gameObject;
        }
        return null;
    }

    static void DestroyIfExists(string n)
    {
        GameObject go = FindByName(n);
        if (go != null) Undo.DestroyObjectImmediate(go);
    }

    static GameObject Group(GameObject parent, string name)
    {
        GameObject g = new GameObject(name);
        g.transform.SetParent(parent.transform, false);
        return g;
    }

    // Piso/laje: de (x0,z0) a (x1,z1), com o topo na altura yTop
    static void Slab(GameObject parent, string name, float x0, float x1, float z0, float z1, float yTop)
    {
        GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        c.name = name;
        c.transform.SetParent(parent.transform, false);
        c.transform.localPosition = new Vector3((x0 + x1) / 2f, yTop - SLAB_T / 2f, (z0 + z1) / 2f);
        c.transform.localScale = new Vector3(x1 - x0, SLAB_T, z1 - z0);
    }

    // Parede reta com vaos. alongX = true: corre ao longo de X em Z = fixedCoord.
    // alongX = false: corre ao longo de Z em X = fixedCoord. y0 = altura da base.
    // Cada vao e (centro, largura, altura, comPorta). comPorta cria uma porta que desliza.
    static void Wall(GameObject parent, string name, bool alongX, float fixedCoord,
                     float from, float to, float y0,
                     params (float c, float w, float h, bool leaf)[] openings)
    {
        GameObject group = Group(parent, name);
        float top = y0 + WALL_H;
        float cursor = from;
        foreach (var op in openings.OrderBy(p => p.c))
        {
            float a = op.c - op.w / 2f;
            float b = op.c + op.w / 2f;
            if (a > cursor) Piece(group, alongX, fixedCoord, cursor, a, y0, top);
            if (y0 + op.h < top) Piece(group, alongX, fixedCoord, a, b, y0 + op.h, top); // verga
            if (op.leaf) Leaf(group, alongX, fixedCoord, op.c, op.w, op.h, y0);
            cursor = b;
        }
        if (cursor < to) Piece(group, alongX, fixedCoord, cursor, to, y0, top);
    }

    static void Piece(GameObject group, bool alongX, float fixedCoord, float a, float b, float y0, float y1)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = "Parede";
        cube.transform.SetParent(group.transform, false);
        float len = b - a;
        float mid = (a + b) / 2f;
        float h = y1 - y0;
        float y = y0 + h / 2f;
        cube.transform.localPosition = alongX ? new Vector3(mid, y, fixedCoord) : new Vector3(fixedCoord, y, mid);
        cube.transform.localScale = alongX ? new Vector3(len, h, T) : new Vector3(T, h, len);
    }

    static void Leaf(GameObject group, bool alongX, float fixedCoord, float c, float w, float h, float y0)
    {
        GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
        leaf.name = "Porta";
        leaf.transform.SetParent(group.transform, false);
        float th = T * 0.6f; // mais fina que a parede: some dentro dela quando abre
        float y = y0 + h / 2f;
        leaf.transform.localPosition = alongX ? new Vector3(c, y, fixedCoord) : new Vector3(fixedCoord, y, c);
        leaf.transform.localScale = alongX ? new Vector3(w, h, th) : new Vector3(th, h, w);
        PortaAutomatica pa = leaf.AddComponent<PortaAutomatica>();
        pa.openOffset = alongX ? new Vector3(w, 0f, 0f) : new Vector3(0f, 0f, w);
    }

    // Porta fixa (nao abre) que tampa um vao da fachada (Z = -10)
    static void ClosedDoor(GameObject parent, string name, float cx, float w, float h)
    {
        GameObject d = GameObject.CreatePrimitive(PrimitiveType.Cube);
        d.name = name;
        d.transform.SetParent(parent.transform, false);
        d.transform.localPosition = new Vector3(cx, h / 2f, -10f);
        d.transform.localScale = new Vector3(w, h, T * 0.6f);
    }

    // Caixa: centro em (cx, cz), tamanho (sx, sy, sz), base na altura baseY
    static GameObject Box(GameObject parent, string name, float cx, float cz,
                          float sx, float sy, float sz, float baseY = 0f)
    {
        GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
        c.name = name;
        c.transform.SetParent(parent.transform, false);
        c.transform.localPosition = new Vector3(cx, baseY + sy / 2f, cz);
        c.transform.localScale = new Vector3(sx, sy, sz);
        return c;
    }

    // Cilindro em pe: diametro d, altura h, base na altura baseY
    static GameObject Cyl(GameObject parent, string name, float cx, float cz,
                          float d, float h, float baseY = 0f)
    {
        GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        c.name = name;
        c.transform.SetParent(parent.transform, false);
        c.transform.localPosition = new Vector3(cx, baseY + h / 2f, cz);
        c.transform.localScale = new Vector3(d, h / 2f, d); // o cilindro do Unity tem 2 m de altura
        return c;
    }

    static void Car(GameObject parent, string name, float cx, float cz)
    {
        GameObject car = Group(parent, name);
        Box(car, "Carroceria", cx, cz, 1.9f, 0.7f, 4.3f, 0.3f);
        Box(car, "Cabine", cx, cz - 0.2f, 1.7f, 0.6f, 2f, 1f);
        float[] dx = { -0.95f, 0.95f };
        float[] dz = { -1.4f, 1.4f };
        foreach (float x in dx)
        {
            foreach (float z in dz)
            {
                GameObject w = Cyl(car, "Roda", cx + x, cz + z, 0.7f, 0.25f);
                w.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                w.transform.localPosition = new Vector3(cx + x, 0.35f, cz + z);
            }
        }
    }
}
