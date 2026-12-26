using HouseBuilder;
using UdonSharp;
using UnityEngine;

/// The small menu that opens in the world at a tapped thing or spot of the floor. One mesh, one draw call, no
/// colliders, same look as the bar. It only shows itself and says which tile a beam meets: HBHand decides when it
/// opens and closes and what a tile does. Once open it does not move. Made by Editor/HouseBuilderBar.cs.
[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class HBTapMenu : UdonSharpBehaviour
{
    public const int LINE = HBMenu.TAPS;          // the item after the tiles: the line to the target
    public const float WIDE = 105, HIGH = 260f / 3;  // a tile, in units
    const int ARRAY = HBBar.ARRAY;                // the arrays of HBBar.shader
    const float ASIDE = 6, STEEP = 60;            // degrees from the crosshair; from this pitch on it opens below it

    public MeshRenderer skin;

    [HideInInspector] public bool open;
    [HideInInspector] public int hover = -1;      // tile under the beam, HBMenu.TAP_*

    private Vector4[] _place, _packed;
    private MaterialPropertyBlock _block;
    private int _tiles, _count;
    private float _step, _grown;
    private bool _dirty, _vr;

    private void Ready()
    {
        if (_place != null) return;
        _place = new Vector4[ARRAY]; _packed = new Vector4[ARRAY / 4]; _block = new MaterialPropertyBlock();
        _block.SetFloat("_Hud", 0);
    }

    /// Opens at a tapped spot in the world. eye, look: where the player sees from. from, dir: the beam. tiles: bits 1 << TAP_*.
    public void Open(Vector3 target, Vector3 eye, Quaternion look, Vector3 from, Vector3 dir, bool vr, int tiles)
    {
        Ready();
        _tiles = tiles; _count = 0; _vr = vr;
        for (int i = 0; i < HBMenu.TAPS; i++) if ((tiles >> i & 1) != 0) _count++;
        Vector3 to = target - eye;
        float far = Mathf.Max(0.3f, to.magnitude), at = vr ? Mathf.Min(0.85f, far * 0.9f) : far;
        // desktop: 315 x 260 mm and gaps of 52 at 3 m; VR: 95 x 80 mm and gaps of 12 at 850 mm
        float wide = vr ? 0.095f / 0.85f * at : 0.315f / 3 * at, high = vr ? 0.08f / 0.85f * at : 0.26f / 3 * at;
        _step = WIDE * (vr ? 107f / 95 : 367f / 315);
        transform.localScale = new Vector3(wide / WIDE, high / HIGH, wide / WIDE);
        Vector3 ahead = to / far;
        Quaternion straight = Quaternion.LookRotation(ahead, Mathf.Abs(ahead.y) > 0.98f ? look * Vector3.up : Vector3.up);
        bool below = ahead.y > Mathf.Sin(STEEP * Mathf.Deg2Rad);
        Stand(eye, straight, at, below);
        open = true;
        if (Aim(from, dir) >= 0) Stand(eye, straight, at, !below); // a hand held high can point through it: then the other side
        Vector3 tip = transform.InverseTransformPoint(target);
        _block.SetVector("_Tip", new Vector4(tip.x, tip.y, tip.z, tip.y < 0 ? -HIGH * 0.5f - 4 : HIGH * 0.5f + 4));
        hover = -1; _grown = 0; skin.enabled = true;
        Draw();
    }

    private void Stand(Vector3 eye, Quaternion straight, float at, bool below)
    {
        Quaternion turn = straight * Quaternion.Euler(below ? ASIDE : -ASIDE, 0, 0);
        transform.SetPositionAndRotation(eye + turn * Vector3.forward * at, turn);
    }

    public void Close() { open = false; hover = -1; skin.enabled = false; }

    private float Middle(int tile)
    {
        int n = 0;
        for (int i = 0; i < tile; i++) if ((_tiles >> i & 1) != 0) n++;
        return (n - (_count - 1) * 0.5f) * _step;
    }

    /// Metres along the beam to a tile, or -1 beside them, also in the gaps. Sets hover.
    public float Aim(Vector3 from, Vector3 dir)
    {
        int was = hover;
        hover = -1;
        float far = -1;
        if (!open) return far;
        Vector3 o = transform.InverseTransformPoint(from), d = transform.InverseTransformVector(dir);
        if (d.z > 0.00001f && o.z < 0)
        {
            float s = -o.z / d.z, x = o.x + d.x * s, y = o.y + d.y * s;
            for (int i = 0; i < HBMenu.TAPS; i++)
                if ((_tiles >> i & 1) != 0 && Mathf.Abs(x - Middle(i)) <= WIDE * 0.5f && Mathf.Abs(y) <= HIGH * 0.5f) { hover = i; far = s; }
        }
        if (hover != was) _dirty = true;
        return far;
    }

    /// For tests: the middle of a tile in the world, or zero when it does not show.
    public Vector3 TilePoint(int tile)
    {
        // from what is drawn: the rig reads this through a copy of the program's fields, and the arrays arrive in it
        return open && _place != null && _place[tile].w > 0 ? transform.TransformPoint(new Vector3(_place[tile].x, 0, 0)) : Vector3.zero;
    }

    private void LateUpdate()
    {
        if (!open || (_grown >= 1 && !_dirty)) return;
        _grown = Mathf.Min(1, _grown + Time.deltaTime / 0.12f);
        Draw();
    }

    /// Draws it fully grown, for still pictures.
    public void Grown() { _grown = 1; Draw(); }

    private void Draw()
    {
        _dirty = false;
        float scale = 0.75f + 0.25f * _grown;
        for (int i = 0; i < HBMenu.TAPS; i++)
        {
            bool on = (_tiles >> i & 1) != 0, h = i == hover;
            _place[i] = new Vector4(Middle(i), 0, h ? 1.06f : scale, on ? Mathf.Max(0.05f, _grown) : 0);
        }
        for (int i = 0; i < HBMenu.TAPS; i += 4) _packed[i / 4] = new Vector4(Pack(i), Pack(i + 1), Pack(i + 2), Pack(i + 3));
        _place[LINE] = new Vector4(0, 0, 1, 0.9f * _grown);
        _block.SetVectorArray("_Place", _place); _block.SetVectorArray("_Look", _packed);
        skin.SetPropertyBlock(_block);
    }

    /// As HBBar.Pack. The state stands for VR here: larger words.
    private float Pack(int i) { return (i == HBMenu.TAP_DELETE ? 1 : 0) + (_vr ? 4 : 0) + (i == hover ? 255 * (8 + 2048) : 0); }
}
