#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Swade;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public class SmokeScenario : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod]
    static void Begin()
    {
        if(!Environment.GetCommandLineArgs().Contains("-swadeSmoke"))return;
        Application.runInBackground=true;
        var go=new GameObject("Smoke");DontDestroyOnLoad(go);go.AddComponent<SmokeScenario>();
    }
    string path;
    bool host;
    int errors;
    float timeout;
    void Fail(string txt,string trace,LogType type){if(type==LogType.Exception||type==LogType.Error)errors++;}
    RenderTexture scene;
    SessionDataCheck table;
    void CaptureTargets(SessionDataCheck game)
    {
        table=game;
        var args=Environment.GetCommandLineArgs();
        int Resolution(string arg,int fallback){
            int i=Array.IndexOf(args,arg);
            return i>=0 && i+1<args.Length && int.TryParse(args[i+1],out var n)?Math.Clamp(n,480,4096):fallback;
        }
        int width=Resolution("-screen-width",Screen.width), height=Resolution("-screen-height",Screen.height);
        scene=new RenderTexture(width,height,24);
        
        Debug.Log("SMOKE TARGET "+width+"x"+height);
        game.view.targetTexture=scene;
        var canvas=game.desk.root.GetComponent<Canvas>();
        canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.sortingOrder=1000;
        canvas.worldCamera=game.view;canvas.planeDistance=game.view.nearClipPlane+.2f;
    }
    IEnumerator Shot(string name){
        yield return new WaitForSecondsRealtime(.5f);
        Canvas.ForceUpdateCanvases();
        // В пакетном режиме Unity не рисует вторую камеру автоматически.
        if (name.StartsWith("tray-"))
        {
            var trayCamera = GameObject.Find("DiceCamera").GetComponent<Camera>();
            if (!trayCamera.targetTexture) Debug.LogError("SMOKE DICE CAMERA FAILURE");
            trayCamera.Render();
        }
        table.view.Render();
        var old=RenderTexture.active;
        RenderTexture.active=scene;
        var pixels=new Texture2D(scene.width,scene.height,TextureFormat.RGB24,false);
        pixels.ReadPixels(new Rect(0,0,scene.width,scene.height),0,0);pixels.Apply();
        File.WriteAllBytes(Path.Combine(path,name+".png"),pixels.EncodeToPNG());
        RenderTexture.active=old;Destroy(pixels);
    }
    IEnumerator Point(Vector2 point,bool held){
        if(Keyboard.current==null)InputSystem.AddDevice<Keyboard>();
        var mouse=Mouse.current??InputSystem.AddDevice<Mouse>();
        InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left,held));
        yield return null;
        yield return null;
    }
    Vector2 Center(Component c)
    {
        var r=(RectTransform)c.transform;
        return table.view.WorldToScreenPoint(r.TransformPoint(r.rect.center));
    }
    IEnumerator Click(Component c)
    {
        yield return null;
        Canvas.ForceUpdateCanvases();
        var point=Center(c);
        if(!table.desk.Over(point))Debug.LogError("SMOKE UI MISS "+c.name+" "+point);
        yield return Point(point,false);
        yield return Point(point,true);
        yield return Point(point,false);
    }
    void Update()
    {
        if(timeout>0 && Time.realtimeSinceStartup>timeout){Debug.LogError("SMOKE TIMEOUT");Application.Quit(3);}
    }
    IEnumerator Press(Key key)
    {
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        yield return null;
    }

    IEnumerator CheckBoardInput(Piece hero)
    {
        var room = table.Room;
        var ui = table.desk;
        var grid = FindAnyObjectByType<GridController>().GetComponent<MeshFilter>();
        Mesh original = grid.sharedMesh;
        room.Submit(new Command("board", key: "width", n: 2));
        if (grid.sharedMesh == original || Mathf.RoundToInt(grid.sharedMesh.bounds.size.x) != room.State.board.width)
            Debug.LogError("SMOKE GRID SIZE FAILURE");
        room.Submit(new Command("board", key: "width", n: -2));
        if (grid.sharedMesh != original) Debug.LogError("SMOKE GRID RESTORE FAILURE");

        Vector2 ScreenAt(Vector3 point) => table.view.WorldToScreenPoint(point);
        Vector2 from = ScreenAt(new Vector3(-2, 0, -4));
        Vector2 to = ScreenAt(new Vector3(2, 0, -4));
        int count = room.State.pieces.Count;
        var ruler = FindAnyObjectByType<RulerTool>().GetComponent<LineRenderer>();
        yield return Click(ui.tools[2]);
        yield return Point(from, true);
        yield return Point(to, true);
        if (!ruler.enabled) Debug.LogError("SMOKE RULER SHOW FAILURE");
        yield return Point(to, false);
        if (ruler.enabled || count != room.State.pieces.Count) Debug.LogError("SMOKE RULER END FAILURE");

        yield return Click(ui.tools[0]);
        Vector3 initial = BoardView.At(hero);
        Vector2 hit = ScreenAt(initial + Vector3.up * .7f);
        Vector2 moved = hit + Vector2.right * (scene.width * .055f);
        yield return Point(hit, true);
        yield return Point(moved, true);
        if (!ui.input.CapturesPointer || ruler.enabled) Debug.LogError("SMOKE DRAG CAPTURE FAILURE");
        yield return Press(Key.Escape);
        yield return Point(moved, false);
        if (ui.input.CapturesPointer || ruler.enabled || BoardView.At(hero) != initial)
            Debug.LogError("SMOKE DRAG CANCEL FAILURE");
        if (ui.view.Pick(hit, false) != hero.id) Debug.LogError("SMOKE CANCEL PICK FAILURE");
        yield return Point(hit, true);
        yield return Point(moved, true);
        yield return Point(moved, false);
        if (initial == BoardView.At(hero) || hero.x != Mathf.Floor(hero.x) + .5f || hero.z != Mathf.Floor(hero.z) + .5f)
            Debug.LogError("SMOKE DRAG SNAP FAILURE " + initial + " -> " + BoardView.At(hero) + " selected " + ui.input.First?.id);
        float yaw = hero.yaw;
        yield return Click(ui.rotate);
        if (Mathf.DeltaAngle(yaw, hero.yaw) != 45) Debug.LogError("SMOKE ROTATION FAILURE");
        room.Submit(new Command("move", hero.id) { x = initial.x, z = initial.z });
        room.Submit(new Command("rotate", hero.id, n: -45));
        ui.input.Select(null);
        Debug.Log("SMOKE BOARD grid, ruler, cancel, drag, rotate");
    }

    IEnumerator Start()
    {
        var args=Environment.GetCommandLineArgs();int at=Array.IndexOf(args,"-swadeSmoke");
        host=args[at+1]=="host";path=Path.GetFullPath(args[at+2]);Directory.CreateDirectory(path);
        timeout=Time.realtimeSinceStartup+105;
        Application.logMessageReceived+=Fail;
        yield return null;
        var menu=FindAnyObjectByType<MenuController>();
        foreach(var input in FindObjectsByType<TMP_InputField>()){
            var field=typeof(MenuController).GetFields(System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).First(f=>f.GetValue(menu) as TMP_InputField==input);
            input.text=field.Name=="nameInput"?"Тест":field.Name=="portInput"?args[at+3]:"127.0.0.1";
        }
        if(host)menu.OnHostClicked();else menu.OnJoinClicked();
        yield return null;yield return null;
        var app=FindAnyObjectByType<SessionDataCheck>();
        var room=app.Room;var ui=app.desk;
        CaptureTargets(app);
        Debug.Log("SMOKE GAME "+room.Status+" "+Screen.width+"x"+Screen.height);
        if(host){
            ui.input.Place("token","Knight",Vector3.zero);
            int i=0;
            foreach(var model in app.catalog.models.Where(v=>v.kind=="token" && v.key!="Knight")){
                ui.input.Place("token",model.key,new Vector3(i%4*2-4,0,i/4*4-2));i++;
            }
            yield return new WaitForSecondsRealtime(3.3f);
            yield return Shot("table-"+scene.width);
            ui.library.Toggle();
            yield return Click(ui.library.compact.tabs[1]);
            yield return Shot("dock-"+scene.width);
            var tile=ui.library.compact.models[0];
            Vector2 center=new Vector2(scene.width*.67f,scene.height*.51f);
            var dragStart=Center(tile);
            yield return Point(dragStart,false);
            yield return Point(dragStart,true);
            yield return Point(Vector2.Lerp(dragStart,center,.15f),true);
            yield return Point(center,true);
            yield return Point(center,false);
            yield return null;
            Debug.Log("SMOKE DROP "+room.State.pieces.Count+" over "+ui.Over(center));
            if(room.State.pieces.Count!=10)Debug.LogError("SMOKE DROP FAILURE");
            ui.library.Toggle();
            var hero=room.State.pieces[0];
            if(ui.view.Pick(app.view.WorldToScreenPoint(BoardView.At(hero)+Vector3.up*.7f),false)!=hero.id)Debug.LogError("SMOKE PICK FAILURE");
            Vector2 hitPoint=app.view.WorldToScreenPoint(BoardView.At(hero)+Vector3.up*.7f);
            yield return Point(hitPoint,true);yield return Point(hitPoint,false);
            if(ui.input.First?.id!=hero.id)Debug.LogError("SMOKE SELECT FAILURE");
            yield return Click(ui.renameToken);
            if(!ui.note.Visible)Debug.LogError("SMOKE NAME WINDOW FAILURE");
            var field=ui.noteText;
            yield return Click(field);
            if(!ui.Typing())Debug.LogError("SMOKE FOCUS FAILURE");
            Vector3 beforeTyping = app.view.transform.position;
            yield return Press(Key.W);
            if (app.view.transform.position != beforeTyping) Debug.LogError("SMOKE CAMERA FOCUS FAILURE");
            field.DeactivateInputField();EventSystem.current.SetSelectedGameObject(null);
            field.text = "Рыцарь";
            ui.PlaceNote();
            if (hero.text != "Рыцарь") Debug.LogError("SMOKE NAME FAILURE");
            yield return Click(ui.gear);
            if (!hero.gear) Debug.LogError("SMOKE GEAR FAILURE");
            yield return Click(ui.attack);
            if (room.State.fx.actor != hero.id) Debug.LogError("SMOKE GESTURE FAILURE");
            ui.input.Select(null);
            yield return CheckBoardInput(hero);
            Vector2 At(Vector3 v)=>app.view.WorldToScreenPoint(v);
            Vector2 start=At(new Vector3(-2,0,-4)),end=At(new Vector3(2,0,-4));
            yield return Click(ui.tools[4]);
            yield return Point(start,true);yield return Point(end,true);yield return Point(end,false);
            var mid=Vector2.Lerp(start,end,.5f);
            if(ui.view.LineAt(mid)==null)Debug.LogError("SMOKE LINE FAILURE");
            yield return Shot("drawing-"+scene.width);
            yield return Click(ui.tools[6]);yield return Point(mid-Vector2.up*34,true);yield return Point(mid+Vector2.up*34,true);yield return Point(mid+Vector2.up*34,false);
            if(room.State.pieces.Any(p=>p.kind=="line"))Debug.LogError("SMOKE ERASE FAILURE");
            yield return Click(ui.tools[0]);ui.input.Place("prop","barrel_large",new Vector3(3.23f,0,-1));
            var prop=room.State.pieces.Last();ui.input.Select(prop.id);yield return Shot("move-"+scene.width);
            var axes=ui.handles.transform;
            Vector2 handle=At(axes.TransformPoint(Vector3.up*.69f));
            yield return Point(handle,true);yield return Point(handle+Vector2.up*53,true);yield return Point(handle+Vector2.up*53,false);
            yield return Click(ui.spin);yield return Shot("rotate-"+scene.width);
            Vector2 arc=At(axes.TransformPoint(new Vector3(.707f,0,.707f)));
            Vector2 to=At(axes.TransformPoint(Vector3.forward));
            yield return Point(arc,true);yield return Point(to,true);yield return Point(to,false);
            Debug.Log("SMOKE POSE "+prop.x+" "+prop.elevation+" "+prop.yaw+" "+prop.pitch+" "+prop.roll);
            if(prop.elevation<=0 || prop.x!=3.23f || Mathf.Abs(Mathf.DeltaAngle(prop.yaw,315))>1)Debug.LogError("SMOKE GIZMO FAILURE");
            ui.input.Select(hero.id);
            ui.Session();
            yield return Click(ui.battle);
            var order = ui.activity;
            var add = order.gmControls.transform.Find("Добавить").GetComponent<UnityEngine.UI.Button>();
            yield return Click(add);
            if (room.State.battle.slots.Count != 1 || room.State.battle.Current != null)
                Debug.LogError("SMOKE ORDER PREP FAILURE");
            ui.input.Select(room.State.pieces[1].id);
            yield return Click(add);
            yield return Click(order.deal);
            if (room.State.battle.slots.Count != 2 || room.State.battle.round != 1)
                Debug.LogError("SMOKE ORDER FAILURE");
            int otherTurn = 1 - room.State.battle.turn;
            yield return Click(order.slots.content.GetChild(otherTurn).GetComponent<DataRow>().primary);
            if (room.State.battle.turn != otherTurn) Debug.LogError("SMOKE MANUAL TURN FAILURE");
            var other = room.State.battle.slots.FindIndex(s => s.pieceId != hero.id);
            yield return Click(order.slots.content.GetChild(other).GetComponent<DataRow>().secondary);
            if (room.State.battle.Current?.pieceId != hero.id || room.State.pieces.Count != 11)
                Debug.LogError("SMOKE REMOVE FAILURE");
            yield return Click(order.deal);
            if (room.State.battle.round != 2) Debug.LogError("SMOKE REDEAL FAILURE");
            for (int index=1; index<7; index++)
            {
                ui.input.Select(room.State.pieces[index].id);
                yield return Click(add);
            }
            ui.input.Select(null);
            yield return Click(order.deal);
            yield return Shot("cards-"+scene.width);
            yield return Click(order.resetOrder);
            if (room.State.battle.slots.Count != 0) Debug.LogError("SMOKE CLEAR FAILURE");
            ui.input.Select(hero.id);
            yield return Click(add);
            yield return Click(order.deal);
            order.initiative.Hide();
            Debug.Log("SMOKE ORDER added, dealt, removed, new round, reset, current " + room.State.battle.Current.card);
            yield return Shot("order-"+scene.width);
            if(args.Contains("-solo")){
                var data=new Campaigns(path);
                data.Write(room.State,"test");
                room.Load(data.Read("test"));
                if(!room.State.pieces.Any(p=>p.kind=="prop" && p.elevation>0 && BoardView.Angles(p).magnitude>1))Debug.LogError("SMOKE LOADED POSE FAILURE");
                if(room.State.battle.deck.Count!=53 || !room.State.pieces[0].gear)Debug.LogError("SMOKE LOAD FAILURE");
                ui.input.Select(room.State.pieces[0].id);yield return null;yield return null;
                Debug.Log("SMOKE RESTORED "+room.State.battle.deck.Count);
            }
            if(!ui.context.gameObject.activeSelf)Debug.LogError("SMOKE CONTEXT FAILURE");
            ui.input.Select(null);
            foreach(var animator in FindObjectsByType<Animator>())
                Debug.Log("SMOKE ANIM "+animator.name+" "+animator.GetCurrentAnimatorStateInfo(0).normalizedTime);
            if(!args.Contains("-solo")){
                while(room.State.players.Count!=2)yield return null;
                ui.input.Select(hero.id);
                ui.People();
                yield return Shot("players-"+scene.width);
                yield return Click(ui.participants.content.GetChild(1).GetComponent<DataRow>().primary);
                if(hero.owner != room.State.players[1].id)Debug.LogError("SMOKE OWNER FAILURE");
                ui.people.Hide();
                ui.input.Select(null);
                while(room.State.pieces[0].x!=3.5f)yield return null;
                Debug.Log("SMOKE HOST MOVE "+room.State.pieces[0].x);
                ui.activity.OpenTray();
                ui.activity.ThrowDie(6);
                ui.activity.ThrowDie(8);
                ui.activity.ThrowDie(6);
                ui.activity.RemoveDie(8);
                ui.activity.ThrowDie(100);
                ui.activity.RollSelected();
                if(room.State.fx.dice.Count != 3 || room.State.fx.dice[2].sides != 100)
                    Debug.LogError("SMOKE TRAY FAILURE");
                Debug.Log("SMOKE TRAY HOST "+room.State.log.Last().message);
                yield return null; // Завершить Destroy старых экземпляров предпросмотра.
                var dice = FindObjectsByType<DicePhysics>();
                if (dice.Length != 4 || dice.Any(die => die.GetComponent<Rigidbody>().isKinematic))
                    Debug.LogError("SMOKE DICE PHYSICS FAILURE");
                yield return new WaitForSecondsRealtime(5);
                if (dice.Any(die => !die.GetComponent<Rigidbody>().isKinematic))
                    Debug.LogError("SMOKE DICE FINISH FAILURE");
                Debug.Log("SMOKE DICE "+dice.Length+" rigidbodies rolled and settled");
                yield return Shot("tray-"+scene.width);
                ui.activity.ClearDice();
                ui.activity.tray.Hide();
                yield return new WaitForSecondsRealtime(2);
                if(!room.State.board.grid || room.State.battle.round!=2)Debug.LogError("SMOKE ACCESS FAILURE");
            }
            while(room.State.pieces.Count<40){
                int n=room.State.pieces.Count;
                ui.input.Place("token","Skeleton_Minion",new Vector3(n%8*2-7,0,n/8*2-7));
            }
            yield return new WaitForSecondsRealtime(1);
            Vector3 beforeMovement = app.view.transform.position;
            yield return Press(Key.W);
            if (app.view.transform.position == beforeMovement) Debug.LogError("SMOKE CAMERA MOVE FAILURE");
            Debug.Log("SMOKE CAMERA " + beforeMovement + " -> " + app.view.transform.position);
            float t=Time.realtimeSinceStartup;
            for(int frame=0;frame<90;frame++){app.view.Render();yield return null;}
            Debug.Log("SMOKE 40 TOKENS 90 FRAMES ms avg "+(Time.realtimeSinceStartup-t)*1000/90);
        }else{
            while(room.State.pieces.Count==0 || room.State.pieces[0].owner!=room.Self)yield return null;
            if(!room.State.pieces.Any(p=>p.kind=="prop" && p.elevation>0 && BoardView.Angles(p).magnitude>1))Debug.LogError("SMOKE REMOTE POSE FAILURE");
            Debug.Log("SMOKE SNAPSHOT "+room.State.pieces.Count+" "+room.State.pieces[0].Name);
            if (!room.State.pieces[0].gear || room.State.battle.Current?.pieceId != room.State.pieces[0].id)
                Debug.LogError("SMOKE REMOTE PIECE FAILURE");
            ui.activity.Order();
            if (ui.activity.gmControls.activeSelf) Debug.LogError("SMOKE CLIENT CONTROLS FAILURE");
            yield return Click(ui.activity.slots.content.GetChild(0).GetComponent<DataRow>().primary);
            bool rejected=false;room.Message+=message=>{if(message.Contains("прав"))rejected=true;};
            room.Submit(new Command("board",key:"grid"));
            room.Submit(new Command("move",room.State.pieces[0].id){x=3,z=1});
            while(!rejected || room.State.pieces[0].x!=3.5f || !room.State.log.Any(e=>e.category=="Кости"))yield return null;
            if (!room.State.log.Last().message.Contains("d100[")) Debug.LogError("SMOKE TRAY CLIENT FAILURE");
            Debug.Log("SMOKE CLIENT MOVE + DENIED + DICE "+room.State.log.Last().message);
            if (room.State.battle.round != 2) Debug.LogError("SMOKE REMOTE ROUND FAILURE");
            yield return Shot("client-"+scene.width);
        }
        Debug.Log("SMOKE DONE errors="+errors);Application.Quit(errors==0?0:2);
    }
}
#endif
