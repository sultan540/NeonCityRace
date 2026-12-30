using UnityEngine;
using Page = RaceMenu.ScreenState;

// All screens use the same virtual canvas. HUD coordinates come from each camera's
// actual viewport, so changing the split never swaps players or clips the panels.
public sealed class RaceInterface
{
    readonly RaceMenu race;
    readonly Font display = Resources.Load<Font>("Display"), labels = Resources.Load<Font>("Labels");
    readonly Texture2D[] maps = {Resources.Load<Texture2D>("DowntownRoute"), Resources.Load<Texture2D>("SkylineRoute")};
    readonly GUIStyle style = new GUIStyle();
    static readonly Color Ice = Hex(0x53F2FF), Pink = Hex(0xFF5983), Gold = Hex(0xFFCC53),
        White = Hex(0xF4F7FF), Grey = Hex(0xA8B9D5), Ink = Hex(0x090D21), Tile = Hex(0x182241),
        Green = Hex(0x63FFA3), Purple = Hex(0xC095FF);
    int selected;
    float w,h,ox,oy;

    public RaceInterface(RaceMenu owner) { race = owner; selected = race.Track; }
    static Color Hex(int n) => new Color32((byte)(n>>16),(byte)(n>>8),(byte)n,255);
    static Color Alpha(Color c, float a) { c.a = a; return c; }
    static string TimeText(float t) => $"{(int)t/60:00}:{(int)t%60:00}.{(int)(t*100)%100:00}";
    static Color Player(int id) => id == 1 ? Ice : Pink;

    static void Box(float x,float y,float width,float height,Color c, Texture tex = null)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(new Rect(x,y,width,height),tex ? tex : Texture2D.whiteTexture);
        GUI.color = old;
    }

    void Text(float x,float y,float width,float height,string text,int size,Color color,
              bool title = false, TextAnchor anchor = TextAnchor.MiddleLeft)
    {
        style.font = title ? display : labels;
        style.fontSize = size;
        style.normal.textColor = color;
        style.alignment = anchor;
        style.wordWrap = false;
        GUI.Label(new Rect(x,y,width,height),text,style);
    }

    void Center(float x,float y,float width,float height,string text,int size,Color color,bool title = false)
        => Text(x,y,width,height,text,size,color,title,TextAnchor.MiddleCenter);

    bool Button(float x,float y,float width,string label,bool primary=false, float height=60)
    {
        Rect r = new Rect(x,y,width,height);
        bool hot = r.Contains(Event.current.mousePosition);
        Box(x,y,width,height,hot ? White : primary ? Ice : Tile);
        Box(x,y,5,height,primary ? White : Ice);
        Center(x,y,width,height,label,23,hot || primary ? Ink : White);
        bool clicked = GUI.Button(r,GUIContent.none,GUIStyle.none);
        if (clicked) RaceSound.Play("Click");
        return clicked;
    }

    public void Draw()
    {
        var old = GUI.matrix;
        float scale = Mathf.Min(Screen.width/1600f,Screen.height/900f);
        if (scale <= 0) return;
        w = Screen.width/scale;
        h = Screen.height/scale;
        ox = (w-1600)/2; oy = (h-900)/2;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
        Page p = race.Page;
        if (p == Page.Race || p == Page.Countdown)
        {
            if (race.VerticalSplit) Box(w/2-2,0,4,h,Ink);
            else Box(0,h/2-2,w,4,Ink);
            foreach (var car in race.Cars) Hud(car);
        }
        else
        {
            Box(0,0,w,h,Alpha(Ink,p == Page.Home ? 0.15f : 0.79f));
            GUI.BeginGroup(new Rect(ox,oy,1600,900));
            switch (p)
            {
                case Page.Home: Home(); break;
                case Page.Select: Selection(); break;
                case Page.Guide: Guide(); break;
                case Page.Settings: Options(); break;
                case Page.Paused: Panel(false); break;
                case Page.Results: Panel(true); break;
                case Page.Loading: Center(0,400,1600,100,"LOADING TRACK",64,Ice,true); break;
            }
            GUI.EndGroup();
        }
        GUI.matrix = old;
    }

    void Home()
    {
        Box(42,42,565,816,Alpha(Ink,0.94f));
        Box(42,42,360,6,Ice);
        Box(402,42,205,6,Pink);
        Text(96,92,470,34,"LOCAL MULTIPLAYER     /     TWO DRIVERS",19,Ice);
        Text(89,132,500,118,"NEON CITY",112,White,true);
        Text(89,225,490,119,"RACING",114,Ice,true);
        if (Button(96,390,450,"Play",true)) race.Switch(Page.Select);
        if (Button(96,462,450,"How to Play")) race.Switch(Page.Guide);
        if (Button(96,534,450,"Settings")) race.Switch(Page.Settings);
        if (Button(96,606,450,"Exit"))
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
        Text(96,751,465,30,"2 TRACKS    /    2 LAPS    /    1 KEYBOARD",18,Grey);
        Text(96,786,455,26,"Press Enter or select Play to choose a track.",17,Grey);
    }

    void Heading(string title,string message)
    {
        Text(100,48,1400,86,title,78,White,true);
        Box(102,151,55,4,Ice);
        Text(172,131,1300,44,message,22,Grey);
    }

    void Selection()
    {
        Heading("TRACK SELECTION","Select a course. The first driver to complete both laps wins.");
        for (int i=0;i<2;i++)
        {
            float x = 100 + 720*i;
            var accent = Player(i+1);
            Box(x,217,680,456,Alpha(Ink,0.97f));
            Box(x,217,680,7,i == selected ? accent : Tile);
            Text(x+38,247,400,47,i == 0 ? "05  /  03" : "06  /  01",24,accent);
            Text(x+38,284,618,88,RaceMenu.NameOf(i).ToUpperInvariant(),68,White,true);
            if (maps[i]) Box(x+38,390,604,104,Color.white,maps[i]);
            Text(x+38,525,610,42,i==0 ? "Split lanes, a left squeeze and a final bridge." :
                "Raised strips, twin lanes and a chain of jumps.",21,Grey);
            float best = RaceMenu.Best(i);
            Text(x+38,585,400,40,best > 0 ? "BEST    " + TimeText(best) : "NO RECORD YET",19,White);
            Center(x+450,585,204,40,i == selected ? "SELECTED" : "SELECT",19,accent);
            Rect rect = new Rect(x,217,680,456);
            if (rect.Contains(Event.current.mousePosition)) Box(x,668,680,5,accent);
            if (GUI.Button(rect,GUIContent.none,GUIStyle.none)) { selected = i; RaceSound.Play("Click"); }
        }
        if (Button(100,740,280,"Back")) race.Switch(Page.Home);
        if (Button(1070,740,430,"Start Race",true))
            race.Load(selected == 0 ? RaceMenu.Downtown : RaceMenu.Skyline,Page.Countdown);
    }

    void Guide()
    {
        Heading("HOW TO PLAY","Pass all four gates in order each lap. Falling returns you to your last gate. Press Esc to pause.");
        Box(100,198,1400,541,Alpha(Ink,0.95f));
        Text(134,214,600,60,"SHARED KEYBOARD",37,White,true);
        Text(420,282,175,35,"PLAYER 1",20,Ice);
        Text(622,282,175,35,"PLAYER 2",20,Pink);
        string[] acts = {"Accelerate","Brake / reverse","Steer","Use nitro","Handbrake","Jump","Respawn"};
        string[] a = {"W","S","A / D","Left Shift","Space","E","R"};
        string[] b = {"Up arrow","Down arrow","Left / Right","Right Shift","Right Alt","Enter","Backspace"};
        for (int i=0;i<acts.Length;i++)
        {
            int y = 329 + i*54;
            Box(132,y,659,1,Tile);
            Text(134,y,275,52,acts[i],21,White);
            Text(420,y,178,52,a[i],21,Ice);
            Text(622,y,177,52,b[i],21,Pink);
        }
        Text(855,214,550,60,"TRACK FEATURES",37,White,true);
        Feature(292,Ice,"NITRO","Store one charge. Press Shift for three seconds of boost.");
        Feature(374,Green,"SPEED PAD","Get an automatic burst of speed for 1.5 seconds.");
        Feature(456,Gold,"JUMP PAD","Drive forward over the arrows to clear a gap.");
        Feature(538,Pink,"SLOW ZONE","Avoid the red stripes. They slow you for 1.7 seconds.");
        Feature(620,Purple,"SHIELD","Block one slow zone or absorb one impact effect.");
        if (Button(100,770,290,"Back")) race.Switch(Page.Home);
        if (Button(1140,770,360,"Choose Track",true)) race.Switch(Page.Select);
    }

    void Feature(float y,Color c,string name,string description)
    {
        Box(856,y,5,55,c);
        Text(875,y-6,570,32,name,19,c);
        Text(875,y+23,605,36,description,19,White);
    }

    void Options()
    {
        Heading("SETTINGS","Your preferences are saved on this computer.");
        Box(100,213,1400,475,Ink);
        for (int i=0;i<2;i++)
        {
            int y = 272+i*85;
            float level = i == 0 ? RaceSound.Music : RaceSound.Sfx;
            Text(175,y,370,56,i == 0 ? "Music" : "Engines and effects",26,White);
            if (Button(680,y,72,"-")) RaceSound.Adjust(i == 0,-0.1f);
            Box(789,y+23,345,11,Tile);
            Box(789,y+23,345*level,11,Ice);
            Text(1165,y,122,54,Mathf.RoundToInt(level*100)+"%",24,White);
            if (Button(1300,y,72,"+")) RaceSound.Adjust(i == 0,0.1f);
        }
        Text(175,460,460,55,"Split screen",26,White);
        if (Button(680,460,692,race.VerticalSplit ? "Side by side" : "Top and bottom")) race.ToggleSplit();
        Text(175,548,450,55,"Camera effects",26,White);
        if (Button(680,548,692,race.Motion ? "Dynamic" : "Reduced motion")) race.ToggleMotion();
        if (Button(100,740,345,"Save and Return",true)) { PlayerPrefs.Save(); race.Switch(Page.Home); }
    }

    void Panel(bool results)
    {
        Box(440,68,720,764,Ink);
        Box(440,68,720,6,results ? Player(race.Winner) : Ice);
        Center(440,106,720,48,RaceMenu.NameOf(race.Track).ToUpperInvariant(),23,Grey);
        string title = results ? "PLAYER " + race.Winner + " WINS!" : "RACE PAUSED";
        Center(440,149,720,107,title,79,White,true);
        Center(440,267,720,49,"RACE TIME     " + TimeText(race.Elapsed),27,Ice);
        if (results)
        {
            Center(440,328,720,48,"1st   Player " + race.Winner + "          /          2nd   Player " + (3-race.Winner),23,White);
            Center(440,392,720,45,race.NewBest ? "NEW TRACK RECORD" : "BEST     "+TimeText(RaceMenu.Best(race.Track)),22,Gold);
        }
        else if (Button(530,380,540,"Resume",true)) race.Pause();
        if (Button(530,460,540,"Restart Race",results)) race.Load(race.Scene,Page.Countdown);
        if (Button(530,540,540,"Track Selection")) race.Load(race.Scene,Page.Select);
        if (Button(530,620,540,"Main Menu")) race.Load(race.Scene,Page.Home);
        Center(450,733,700,38,results ? "RACE COMPLETE" : "Press Esc to resume.",18,Grey);
    }

    void Hud(RaceCarController car)
    {
        var r = car.followCamera.rect;
        float x=r.x*w, y=(1-r.yMax)*h, width=r.width*w, height=r.height*h;
        Color color = Player(car.player);
        Box(x+24,y+18,435,62,Alpha(Ink,0.92f));
        Box(x+24,y+18,5,62,color);
        Text(x+44,y+18,117,62,"PLAYER "+car.player,20,color);
        Text(x+163,y+18,151,62,"POS  "+race.Position(car)+"/2",20,White);
        Text(x+280,y+18,167,62,"LAP  "+car.Lap+"/2",20,White);
        Box(x+width-212,y+18,188,62,Alpha(Ink,0.92f));
        Center(x+width-212,y+18,188,62,TimeText(race.Elapsed),27,White);
        Box(x+24,y+height-94,172,72,Alpha(Ink,0.93f));
        Text(x+41,y+height-96,97,72,Mathf.RoundToInt(car.Kph).ToString("000"),51,White,true);
        Text(x+125,y+height-77,68,53,"km/h",18,color);
        float end=x+width-277, bottom=y+height-94;
        Box(end,bottom,253,72,Alpha(Ink,0.94f));
        string mode = car.Slowed ? "SLOWED" : car.Nitro>0 ? "NITRO    "+car.Nitro.ToString("0.0")+"s" :
                      car.Boosted ? "SPEED BOOST" : car.Charged ? "NITRO READY" : "NITRO EMPTY";
        Text(end+14,bottom+1,227,37,mode,19,car.Slowed ? Pink : color);
        Text(end+14,bottom+34,230,29,"GATES   "+car.Passed+"/4"+(car.Shield ? "    SHIELD" : ""),17,car.Shield ? Purple : White);
        float from = x+width/2-155, len = 310;
        if (width > 900)
        {
            Box(from,bottom+34,len,5,Tile);
            foreach(float z in race.GateZ) Box(from+len*Mathf.InverseLerp(race.StartZ,race.FinishZ,z)-1,bottom+30,3,13,Grey);
            foreach (var c in race.Cars)
                Box(from+len*Mathf.InverseLerp(race.StartZ,race.FinishZ,c.transform.position.z)-5,
                    bottom+(c.player==1 ? 23 : 40),11,11,Player(c.player));
        }
        string alert = car.Recovering ? "RESPAWNING" : car.WrongWay ? "WRONG WAY" : car.Notice;
        if (race.Page == Page.Countdown || race.Elapsed < 0.75f)
        {
            string count = race.Page == Page.Countdown ? Mathf.CeilToInt(race.Countdown).ToString() : "GO!";
            Center(x+3,y+height*0.26f+4,width,119,count,105,Ink,true);
            Center(x,y+height*0.26f,width,119,count,105,Gold,true);
        }
        else
        {
            if (alert.Length == 0) alert = RouteHint(car.transform.position.z);
            if (alert.Length == 0) return;
            Box(x+width/2-189,y+93,378,44,Alpha(Ink,0.87f));
            Center(x+width/2-189,y+93,378,44,alert,20,car.WrongWay ? Pink : Gold);
        }
    }

    string RouteHint(float z)
    {
        if (race.Track == 0)
        {
            if (z>134 && z<162) return "MERGE TO THE CENTRE";
            if (z>222 && z<248) return "KEEP LEFT";
            if (z>281 && z<308) return "AIM FOR THE CENTRE";
            if (z>332 && z<349) return "CHOOSE A SIDE";
        }
        else if (z>187 && z<215) return "CHOOSE A SIDE";
        return "";
    }
}
