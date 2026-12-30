using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-100)]
public sealed class RaceMenu : MonoBehaviour
{
    public enum ScreenState { Home, Select, Guide, Settings, Countdown, Race, Paused, Results, Loading }
    public const int Laps = 2, Checks = 4;
    public const string Downtown = "NeonDowntown", Skyline = "NeonSkyline";
    public static RaceMenu Current { get; private set; }
    public static bool Driving => Current && Current.Page == ScreenState.Race;
    public ScreenState Page { get; private set; }
    public RaceCarController[] Cars { get; private set; }
    public float Elapsed { get; private set; }
    public float Countdown { get; private set; }
    public float StartZ { get; private set; }
    public float FinishZ => transform.position.z;
    public int Winner { get; private set; }
    public int Track { get; private set; }
    public bool NewBest { get; private set; }
    public bool VerticalSplit { get; private set; }
    public bool Motion { get; private set; }
    public float[] GateZ { get; } = new float[Checks+1];

    static ScreenState next = ScreenState.Home;
    ScreenState resume;
    RaceInterface ui;
    int pending;
    float crossing;
    public string Scene => SceneManager.GetActiveScene().name;
    public static float Best(int track) => PlayerPrefs.GetFloat("ncr.record." + track, 0);
    public static string NameOf(int track) => track == 0 ? "Neon Downtown" : "Neon Skyline";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { next = ScreenState.Home; Current = null; }

    void Awake()
    {
        Current = this;
        Track = Scene == Skyline ? 1 : 0;
        Motion = PlayerPrefs.GetInt("ncr.motion", 1) == 1;
        VerticalSplit = PlayerPrefs.GetInt("ncr.vertical", 0) == 1;
        Cars = FindObjectsOfType<RaceCarController>();
        Array.Sort(Cars, (a,b) => a.player.CompareTo(b.player));
        StartZ = Cars[0].transform.position.z;
        foreach (var gate in FindObjectsOfType<RaceGate>())
            GateZ[gate.gateIndex-1] = gate.transform.position.z;
        Shader.SetGlobalFloat("_Skyline", Track);
        RaceSound.Open(gameObject);
        ui = new RaceInterface(this);
        Switch(next);
        next = ScreenState.Home;
        Application.targetFrameRate = 60;
    }

    void Start()
    {
        if (Page == ScreenState.Countdown)
        {
            Countdown = 3;
            RaceSound.Play("Tick", 0.8f);
        }
    }

    public void Switch(ScreenState page)
    {
        Page = page;
        Time.timeScale = page == ScreenState.Race ? 1 : 0;
        RaceSound.SetPaused(page == ScreenState.Paused);
        Cursor.visible = page != ScreenState.Race && page != ScreenState.Countdown;
    }

    public void Load(string scene, ScreenState page)
    {
        if (Page == ScreenState.Loading) return;
        next = page;
        Switch(ScreenState.Loading);
        SceneManager.LoadScene(scene);
    }

    public void Pause()
    {
        if (Page == ScreenState.Paused) Switch(resume);
        else if (Page == ScreenState.Race || Page == ScreenState.Countdown)
        {
            resume = Page;
            Switch(ScreenState.Paused);
        }
        RaceSound.Play("Click");
    }

    public void ToggleSplit()
    {
        VerticalSplit = !VerticalSplit;
        PlayerPrefs.SetInt("ncr.vertical", VerticalSplit ? 1 : 0);
    }

    public void ToggleMotion()
    {
        Motion = !Motion;
        PlayerPrefs.SetInt("ncr.motion", Motion ? 1 : 0);
    }

    void Update()
    {
        ResolveFinish();
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (Page == ScreenState.Race || Page == ScreenState.Countdown || Page == ScreenState.Paused) Pause();
            else if (Page == ScreenState.Results) Load(Scene, ScreenState.Home);
            else if (Page != ScreenState.Loading) { PlayerPrefs.Save(); Switch(ScreenState.Home); }
            return;
        }
        if (Page == ScreenState.Countdown)
        {
            int before = Mathf.CeilToInt(Countdown);
            Countdown = Mathf.Max(0, Countdown - Time.unscaledDeltaTime);
            if (Countdown <= 0)
            {
                Switch(ScreenState.Race);
                RaceSound.Play("Go", 0.85f);
            }
            else if (before != Mathf.CeilToInt(Countdown)) RaceSound.Play("Tick", 0.8f);
        }
        else if (Page == ScreenState.Home && Input.GetKeyDown(KeyCode.Return))
            Switch(ScreenState.Select);
    }

    void FixedUpdate()
    {
        ResolveFinish();
        if (Driving) Elapsed += Time.fixedDeltaTime;
    }

    public void Cross(RaceCarController car, RaceGate gate, float fraction)
    {
        if (!Driving || car.Recovering || gate.gateIndex <= car.Passed) return;
        if (gate.gateIndex != car.Passed + 1)
        {
            car.Message("MISSED GATE  /  RESET TO RETRY", 2);
            return;
        }
        if (!gate.IsFinish)
        {
            car.SaveGate(gate);
            RaceSound.Play("Gate", 0.65f, car.player);
            return;
        }
        if (car.Lap < Laps)
        {
            car.NextLap();
            RaceSound.Play("Go", 0.55f, car.player);
            return;
        }
        // Resolve after both cars' callbacks. Compare sub-step times for a photo finish.
        if (pending == 0 || fraction < crossing || (fraction == crossing && car.player < pending))
        {
            pending = car.player;
            crossing = fraction;
        }
    }

    void ResolveFinish()
    {
        if (!Driving || pending == 0) return;
        Winner = pending;
        pending = 0;
        Elapsed = Mathf.Max(0, Elapsed - (1 - crossing) * Time.fixedDeltaTime);
        NewBest = Best(Track) <= 0 || Elapsed < Best(Track);
        if (NewBest)
        {
            PlayerPrefs.SetFloat("ncr.record." + Track, Elapsed);
            PlayerPrefs.Save();
        }
        Switch(ScreenState.Results);
        RaceSound.Play("Win", 0.85f);
    }

    public int Position(RaceCarController car)
    {
        if (Winner > 0) return Winner == car.player ? 1 : 2;
        var other = Cars[2 - car.player];
        if (car.Lap != other.Lap) return car.Lap > other.Lap ? 1 : 2;
        if (car.Passed != other.Passed) return car.Passed > other.Passed ? 1 : 2;
        float delta = car.transform.position.z - other.transform.position.z;
        return Mathf.Abs(delta) < 0.001f ? car.player : delta > 0 ? 1 : 2;
    }

    void OnGUI() { if (ui != null) ui.Draw(); }

    void OnDestroy()
    {
        if (Current != this) return;
        Current = null;
        Cursor.visible = true;
        Time.timeScale = 1;
        AudioListener.pause = false;
    }
}
