using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using dnlib.DotNet;
using dnlib.DotNet.Emit;
using static dnlib.DotNet.Emit.OpCodes;

class QuickSave {
    static ModuleDefMD mod;
    static List<MemberRef> refs;
    static TypeDef T(string name) { return mod.Types.Single(t=>t.Name==name); }
    static FieldDef F(string path) { var pair=path.Split('.');return T(pair[0]).Fields.Single(f=>f.Name==pair[1]); }
    static MethodDef M(string path) { var pair=path.Split('.');return T(pair[0]).Methods.Single(f=>f.Name==pair[1]); }
    static MemberRef R(string path,string sig="") {
        return refs.First(r=>r.DeclaringType.Name+"."+r.Name==path && r.FullName.Contains(sig));
    }
    static MethodDef New(string owner,string name) {
        var m=new MethodDefUser(name,MethodSig.CreateInstance(mod.CorLibTypes.Void),MethodAttributes.Assembly|MethodAttributes.HideBySig);
        T(owner).Methods.Add(m);m.Body=new CilBody();return m;
    }
    static FieldDef Flag(string name) {
        var f=new FieldDefUser(name,new FieldSig(mod.CorLibTypes.Boolean),FieldAttributes.Private|FieldAttributes.NotSerialized);
        T("SaveManager").Fields.Add(f);return f;
    }
    static IList<Instruction> il;
    static void E(OpCode op, object arg=null){il.Add(new Instruction(op,arg));}
    static void Self(){E(Ldarg_0);}
    static void Player(){Self();E(Ldfld,F("SaveManager.gameManager"));E(Ldfld,F("GameManager.playerRay"));}
    static void CC(){Player();E(Ldfld,F("PlayerRay.characterController"));}
    static void Camera(){Player();E(Ldfld,F("PlayerRay.fpsController"));E(Ldfld,F("FirstPersonController.m_cameraController"));}
    static void Key(string s){E(Ldstr,"ICS2.F5.v2."+s);}
    static void Read(string s){Key(s);E(Ldc_R4,0f);E(Call,R("FBPP.GetFloat"));}
    static void Expose(FieldDef f){if(f.IsPrivate) f.Access=FieldAttributes.Assembly;}
    static Instruction Label(){return new Instruction(Nop);}
    static void Mark(Instruction i){il.Add(i);}
    static void Copy(MethodDef dest,MethodDef src,int start,int stop){
        var a=src.Body.Instructions.Where(i=>i.Offset>=start && i.Offset<stop).ToArray();
        var map=a.ToDictionary(i=>i,i=>i.Clone());
        foreach(var i in a){
            var j=map[i];
            if(i.Operand is Instruction) j.Operand=map[(Instruction)i.Operand];
            if(i.Operand is Local) j.Operand=dest.Body.Variables[((Local)i.Operand).Index];
            dest.Body.Instructions.Add(j);
        }
    }
    static MemberRef ListRef(string type,string fn) {
        return refs.First(r=>r.FullName.Contains("List`1<"+type+">::"+fn+"("));
    }
    static Local Temp(MethodDef m,TypeSig t){var v=new Local(t);m.Body.Variables.Add(v);return v;}
    static void Inc(Local i){E(Ldloc,i);E(Ldc_I4_1);E(Add);E(Stloc,i);}
    static void Zero(Local i){E(Ldc_I4_0);E(Stloc,i);}
    static void DKey(string kind, Local i){
        Key("order."+kind+".");E(Ldloca,i);E(Call,R("Int32.ToString","()"));
        E(Call,R("String.Concat","(System.String,System.String)"));
    }
    static void Z(){Self();E(Ldfld,F("SaveManager.gameManager"));E(Ldfld,F("GameManager.zamazorManager"));}
    static void Msg(string msg){
        E(Ldsfld,F("HeaderInfoManager.Instance"));E(Ldstr,msg);E(Ldc_R4,4f);E(Callvirt,M("HeaderInfoManager.OpenHeaderInfo"));
    }
    static void AllItems(){E(Ldsfld,F("GameManager.Instance"));E(Ldfld,F("GameManager.allGameItems"));}
    static void Delivery(MethodDef write,MethodDef load,MethodDef save){
        var z=T("ZamazorManager");
        var blocked=new FieldDefUser("qsMissingOrder",new FieldSig(mod.CorLibTypes.Boolean),FieldAttributes.Assembly|FieldAttributes.NotSerialized);z.Fields.Add(blocked);
        var busy=new FieldDefUser("qsUnloading",new FieldSig(mod.CorLibTypes.Boolean),FieldAttributes.Assembly|FieldAttributes.NotSerialized);
        z.Fields.Add(busy);
        var spawn=M("ZamazorManager.SpawnAllDeliveryItems");
        var a=spawn.Body.Instructions;
        int k=a.IndexOf(a.Single(x=>x.Operand==M("ZamazorManager.DelayedSpawn")))-2;
        a.Insert(k++,new Instruction(Ldarg_0));a.Insert(k++,new Instruction(Ldc_I4_1));a.Insert(k,new Instruction(Stfld,busy));
        var move=z.NestedTypes.Single(t=>t.Name.String.StartsWith("<DelayedSpawn>")).Methods.Single(m=>m.Name=="MoveNext");
        a=move.Body.Instructions;k=a.IndexOf(a.Single(x=>x.Offset==592-12))+1;
        a.Insert(k++,new Instruction(Ldloc_2));a.Insert(k++,new Instruction(Ldc_I4_0));a.Insert(k,new Instruction(Stfld,busy));
        move.Body.SimplifyBranches();move.Body.OptimizeBranches();
        // Serialize both queues in FIFO order. Prices are display strings only.
        var store=New("ZamazorManager","QSStoreOrders");il=store.Body.Instructions;
        var num=mod.CorLibTypes.Int32;
        var order=Temp(store,T("MyOrder").ToTypeSig());var n=Temp(store,num);var i=Temp(store,num);
        var j=Temp(store,num);var flat=Temp(store,num);
        var getItem=new MemberRefUser(mod,"get_Item",ListRef("MyOrder","get_Item").MethodSig,ListRef("ItemObject","Add").Class);
        Zero(n);Zero(flat);
        foreach(string queue in new[]{"readytoDeliveryOrders","myOrders"}){
            var f=F("ZamazorManager."+queue);
            var loop=Label();var stop=Label();var inner=Label();var next=Label();
            Zero(i);Mark(loop);E(Ldloc,i);Self();E(Ldfld,f);E(Callvirt,ListRef("MyOrder","get_Count"));E(Bge,stop);
            Self();E(Ldfld,f);E(Ldloc,i);E(Callvirt,ListRef("MyOrder","get_Item"));E(Stloc,order);
            DKey("price",n);E(Ldloc,order);E(Ldfld,F("MyOrder.priceTxt"));E(Callvirt,R("Text.get_text","UnityEngine.UI.Text::"));E(Call,R("FBPP.SetString"));
            DKey("size",n);E(Ldloc,order);E(Ldfld,F("MyOrder.orderedItems"));E(Callvirt,ListRef("ItemObject","get_Count"));E(Call,R("FBPP.SetInt"));
            Zero(j);Mark(inner);E(Ldloc,j);E(Ldloc,order);E(Ldfld,F("MyOrder.orderedItems"));E(Callvirt,ListRef("ItemObject","get_Count"));E(Bge,next);
            DKey("tag",flat);E(Ldloc,order);E(Ldfld,F("MyOrder.orderedItems"));E(Ldloc,j);E(Callvirt,getItem);
            E(Ldfld,F("ItemObject.itemTag"));E(Call,R("FBPP.SetString"));Inc(flat);Inc(j);E(Br,inner);
            Mark(next);Inc(i);Inc(n);E(Br,loop);Mark(stop);
        }
        Key("orders");E(Ldloc,n);E(Call,R("FBPP.SetInt"));
        var finish=Label();Self();E(Ldfld,F("ZamazorManager.tutorialHelper"));E(Brfalse,finish);
        Self();E(Ldfld,F("ZamazorManager.tutorialHelper"));E(Ldfld,F("TutorialHelper.lastID"));E(Ldc_I4_6);E(Bne_Un,finish);
        E(Ldloc,n);E(Brfalse,finish);E(Ldstr,"currenttutorialsave");E(Ldc_I4_6);E(Call,R("FBPP.SetInt"));Mark(finish);E(Ret);
        var restore=New("ZamazorManager","QSRestoreOrders");il=restore.Body.Instructions;
        order=Temp(restore,T("MyOrder").ToTypeSig());n=Temp(restore,num);i=Temp(restore,num);j=Temp(restore,num);flat=Temp(restore,num);
        var size=Temp(restore,num);var tag=Temp(restore,mod.CorLibTypes.String);var pos=Temp(restore,num);
        var done=Label();var outer=Label();var inner2=Label();var endOrder=Label();var find=Label();var found=Label();var dispatch=Label();var bad=Label();
        Key("orders");E(Ldc_I4_0);E(Call,R("FBPP.GetInt"));E(Stloc,n);E(Ldloc,n);E(Ldc_I4_0);E(Ble,done);
        foreach(var q in new[]{"myOrders","readytoDeliveryOrders"}){
            Self();E(Ldfld,F("ZamazorManager."+q));E(Callvirt,ListRef("MyOrder","get_Count"));E(Brtrue,done);
        }
        // First pass validates the entire saved catalog before creating any orders.
        var pass=Temp(restore,num);Zero(pass);var restart=Label();Mark(restart);Zero(i);Zero(flat);
        Mark(outer);E(Ldloc,i);E(Ldloc,n);E(Bge,dispatch);
        DKey("size",i);E(Ldc_I4_0);E(Call,R("FBPP.GetInt"));E(Stloc,size);
        E(Ldloc,size);E(Ldc_I4_0);E(Ble,bad);
        var scan=Label();E(Ldloc,pass);E(Brfalse,scan);
        var pay=M("ZamazorManager.CompletePayment").Body.Instructions;
        Self();E(Ldfld,F("ZamazorManager.orderPrefab"));Self();E(Ldfld,F("ZamazorManager.orderParent"));
        E(Call,pay.Single(x=>x.Offset==68-12).Operand);E(Callvirt,pay.Single(x=>x.Offset==92-12).Operand);E(Stloc,order);
        E(Ldloc,order);E(Ldfld,F("MyOrder.priceTxt"));DKey("price",i);E(Ldstr,"");E(Call,R("FBPP.GetString"));E(Callvirt,R("Text.set_text","UnityEngine.UI.Text::"));
        E(Ldloc,order);E(Ldfld,F("MyOrder.piecesTxt"));E(Ldloca,size);E(Call,R("Int32.ToString","()"));E(Callvirt,R("Text.set_text","UnityEngine.UI.Text::"));
        foreach(var obj in new[]{"notYetDeliveredObj","ontheWayObj","deliveredObj"}){
            E(Ldloc,order);E(Ldfld,F("MyOrder."+obj));E(obj=="notYetDeliveredObj"?Ldc_I4_1:Ldc_I4_0);E(Callvirt,R("GameObject.SetActive"));
        }
        E(Ldloc,order);E(Ldc_I4_0);E(Stfld,F("MyOrder.delivered"));
        Mark(scan);Zero(j);Mark(inner2);E(Ldloc,j);E(Ldloc,size);E(Bge,endOrder);
        DKey("tag",flat);E(Ldstr,"");E(Call,R("FBPP.GetString"));E(Stloc,tag);
        Zero(pos);Mark(find);E(Ldloc,pos);AllItems();E(Ldlen);E(Conv_I4);E(Bge,bad);
        var skip=Label();AllItems();E(Ldloc,pos);E(Ldelem_Ref);E(Brfalse,skip);
        AllItems();E(Ldloc,pos);E(Ldelem_Ref);E(Ldfld,F("ItemObject.itemTag"));E(Ldloc,tag);E(Call,R("String.op_Equality"));E(Brtrue,found);
        Mark(skip);Inc(pos);E(Br,find);
        Mark(found);var advance=Label();E(Ldloc,pass);E(Brfalse,advance);
        E(Ldloc,order);E(Ldfld,F("MyOrder.orderedItems"));AllItems();E(Ldloc,pos);E(Ldelem_Ref);E(Callvirt,ListRef("ItemObject","Add"));
        Mark(advance);Inc(flat);Inc(j);E(Br,inner2);
        Mark(endOrder);var more=Label();E(Ldloc,pass);E(Brfalse,more);
        Self();E(Ldfld,F("ZamazorManager.myOrders"));E(Ldloc,order);E(Callvirt,ListRef("MyOrder","Add"));
        Mark(more);Inc(i);E(Br,outer);
        Mark(dispatch);var send=Label();E(Ldloc,pass);E(Brtrue,send);Inc(pass);E(Br,restart);
        Mark(send);
        var go=Label();Self();E(Ldfld,F("ZamazorManager.tutorialHelper"));E(Brfalse,go);
        Self();E(Ldfld,F("ZamazorManager.tutorialHelper"));E(Ldfld,F("TutorialHelper.lastID"));E(Ldc_I4_6);E(Bge,go);
        E(Ldstr,"currenttutorialsave");E(Ldc_I4_0);E(Call,R("FBPP.GetInt"));E(Ldc_I4_6);E(Bne_Un,go);
        E(Ldstr,"tutorialstatus");E(Ldstr,"");E(Call,R("FBPP.GetString"));E(Ldstr,"ended");E(Call,R("String.op_Equality"));E(Brtrue,go);
        Self();E(Ldfld,F("ZamazorManager.tutorialHelper"));E(Ldc_I4_6);E(Callvirt,M("TutorialHelper.OpenTutorialHelperPanel"));
        Mark(go);Self();E(Ldc_R4,60f);E(Stfld,F("ZamazorManager.timer"));E(Ret);
        Mark(bad);Self();E(Ldc_I4_1);E(Stfld,blocked);Msg("QuickSave: товар не найден. Не перезаписывайте сохранение.");Mark(done);E(Ret);
        il=new List<Instruction>();var checkUnload=Label();Z();E(Ldfld,blocked);E(Brfalse,checkUnload);Msg("Не удалось восстановить заказ. F5 отменено.");E(Ret);Mark(checkUnload);var ok=Label();Z();E(Ldfld,busy);E(Brfalse,ok);
        Msg("Идёт разгрузка. После неё нажмите F5 ещё раз.");E(Ret);Mark(ok);
        foreach(var x in il.Reverse())write.Body.Instructions.Insert(0,x);
        il=new List<Instruction>();Z();E(Callvirt,store);
        var wi=write.Body.Instructions;int at=wi.IndexOf(wi.Single(x=>x.Operand==R("FBPP.Save")));
        foreach(var x in il)wi.Insert(at++,x);
        il=new List<Instruction>();Z();E(Callvirt,restore);
        foreach(var x in il)load.Body.Instructions.Insert(load.Body.Instructions.Count-1,x);
        il=new List<Instruction>();Key("orders");E(Call,R("FBPP.DeleteKey"));
        foreach(var x in il.Reverse())save.Body.Instructions.Insert(0,x);
    }
    static void Power(MethodDef write,MethodDef load,MethodDef save){
        var sw=F("GameManager.electricalSwitch");var timer=F("GameManager.electricalswitchtimer");
        var on=F("ElectricalSwitch.electric");Expose(on);
        var store=New("GameManager","QSPowerStore");il=store.Body.Instructions;
        Key("power");Self();E(Ldfld,sw);E(Ldfld,on);E(Call,R("FBPP.SetInt"));
        Key("powerTimer");Self();E(Ldfld,timer);E(Call,R("FBPP.SetFloat"));E(Ret);
        var restore=New("GameManager","QSPowerRestore");il=restore.Body.Instructions;
        var end=new Instruction(Ret);var off=Label();
        Key("power");E(Call,R("FBPP.HasKey"));E(Brfalse,end);
        Self();Read("powerTimer");E(Stfld,timer);
        Key("power");E(Ldc_I4_0);E(Call,R("FBPP.GetInt"));E(Brfalse,off);
        Self();E(Ldfld,sw);E(Ldfld,on);E(Brtrue,end);
        Self();E(Ldfld,sw);E(Callvirt,M("ElectricalSwitch.SwitchOpened"));E(Ret);
        Mark(off);Self();E(Ldfld,sw);E(Ldfld,on);E(Brfalse,end);
        Self();E(Ldfld,sw);E(Callvirt,M("ElectricalSwitch.SwitchClosed"));Mark(end);
        il=new List<Instruction>();Self();E(Ldfld,F("SaveManager.gameManager"));E(Callvirt,store);
        var w=write.Body.Instructions;int at=w.IndexOf(w.Single(x=>x.Operand==R("FBPP.Save")));
        foreach(var x in il)w.Insert(at++,x);
        il=new List<Instruction>();Self();E(Ldfld,F("SaveManager.gameManager"));E(Callvirt,restore);
        foreach(var x in il)load.Body.Instructions.Insert(load.Body.Instructions.Count-1,x);
        il=new List<Instruction>();Key("power");E(Call,R("FBPP.DeleteKey"));Key("powerTimer");E(Call,R("FBPP.DeleteKey"));
        foreach(var x in il.Reverse())save.Body.Instructions.Insert(0,x);
    }
    static void Tutorial(){
        var panel=M("TutorialHelper.OpenTutorialHelperPanel");
        var code=panel.Body.Instructions;
        var first=code.First();
        // Repeated triggers can store a lower ID even though the UI ignores them.
        il=new List<Instruction>();
        E(Ldarg_1);Self();E(Ldfld,F("TutorialHelper.lastID"));E(Bge,first);E(Ret);
        foreach(var x in il.Reverse())code.Insert(0,x);
        panel.Body.SimplifyBranches();panel.Body.OptimizeBranches();
        // Only offer manual recovery on the same pcReady path as vanilla stage 7 -> 8.
        var table=M("TableManager.Update");
        code=table.Body.Instructions;
        var at=code.Single(x=>x.Offset==0x70);
        int index=code.IndexOf(at);
        if(code[index-2].Operand!=F("TableController.pcReady") || code[index-1].OpCode!=Brfalse_S)
            throw new Exception("Unexpected tutorial gate");
        var fix=New("TutorialHelper","QSRepairTutorial");
        il=fix.Body.Instructions;
        var end=new Instruction(Ret);
        Self();E(Ldfld,F("TutorialHelper.lastID"));E(Ldc_I4_5);E(Bne_Un,end);
        E(Ldc_I4,288);E(Call,R("Input.GetKeyDown","KeyCode"));E(Brfalse,end);
        E(Ldstr,"tutorialstatus");E(Ldstr,"");E(Call,R("FBPP.GetString"));E(Ldstr,"ended");E(Call,R("String.op_Equality"));E(Brtrue,end);
        E(Ldsfld,F("GameManager.Instance"));E(Ldfld,F("GameManager.gamePaused"));E(Brtrue,end);
        E(Ldsfld,F("GameManager.Instance"));E(Ldfld,F("GameManager.playerRay"));E(Ldfld,F("PlayerRay.freezed"));E(Brtrue,end);
        foreach(var field in new[]{"myOrders","readytoDeliveryOrders"}){
            E(Ldsfld,F("GameManager.Instance"));E(Ldfld,F("GameManager.zamazorManager"));
            E(Ldfld,F("ZamazorManager."+field));E(Callvirt,ListRef("MyOrder","get_Count"));E(Brtrue,end);
        }
        Self();E(Ldc_I4_8);E(Call,panel);Mark(end);
        code.Insert(index++,new Instruction(Ldsfld,F("GameManager.Instance")));
        code.Insert(index++,new Instruction(Ldfld,F("GameManager.tutorialHelper")));
        code.Insert(index,new Instruction(Callvirt,fix));
        table.Body.SimplifyBranches();table.Body.OptimizeBranches();
    }
    static void CM(){E(Ldsfld,F("GameManager.Instance"));E(Ldfld,F("GameManager.civilManager"));}
    static void Crowd(){CM();E(Ldfld,F("CivilManager.allCivils"));}
    static void Tables(){E(Ldsfld,F("GameManager.Instance"));E(Ldfld,F("GameManager.tableManager"));E(Ldfld,F("TableManager.allTables"));}
    static void CK(Local n,string field){DKey("cafe25."+field,n);}
    static void CI(Local n,string field){CK(n,field);E(Ldc_I4_0);E(Call,R("FBPP.GetInt"));}
    static void CF(Local n,string field){CK(n,field);E(Ldc_R4,0f);E(Call,R("FBPP.GetFloat"));}
    static void Pos(Local t){E(Ldloc,t);E(Callvirt,R("Component.get_transform"));E(Callvirt,R("Transform.get_position"));}
    static void InsertBefore(MethodDef m,Instruction target){
        var a=m.Body.Instructions;int j=a.IndexOf(target);foreach(var x in il)a.Insert(j++,x);
    }
    static void Cafe(MethodDef write,MethodDef load,MethodDef save){
        // Build small helpers from the supported game's own animation and navigation instructions.
        // The normal game leaves 1.2 seconds between sitting down and moving to sitPos2.
        // Restore an active session without generating another access request.
        var sit=New("Civil","QSSeat");il=sit.Body.Instructions;
        foreach(var k in new[]{"ForceToWalking","openchangesitanim","openchangesitanim2","QSFinishSeat"}){
            Self();E(Ldstr,k);E(Call,R("MonoBehaviour.CancelInvoke","(System.String)"));
        }
        Copy(sit,M("Civil.Update"),0x75,0x97);
        foreach(var trigger in new[]{"sit","backsit"}){
            Self();E(Ldfld,F("Civil.anim"));E(Ldstr,trigger);E(Callvirt,R("Animator.ResetTrigger","(System.String)"));
        }
        Self();E(Ldc_I4_0);E(Stfld,F("Civil.changeSitAnim"));
        Copy(sit,M("Civil.Update"),0x52c,0x5dc);
        Self();E(Ldstr,"QSFinishSeat");E(Ldc_R4,1.2f);E(Call,R("MonoBehaviour.Invoke","(System.String,System.Single)"));E(Ret);
        var finishSeat=New("Civil","QSFinishSeat");il=finishSeat.Body.Instructions;
        var doneSeat=new Instruction(Ret);
        Self();E(Ldfld,F("Civil.myEnum"));E(Ldc_I4_7);E(Bne_Un,doneSeat);
        Self();E(Ldfld,F("Civil.sittedComputer"));E(Brfalse,doneSeat);
        Self();E(Ldfld,F("Civil.myTableController"));E(Ldnull);E(Call,R("Object.op_Equality","UnityEngine.Object"));E(Brtrue,doneSeat);
        foreach(var f in new[]{"pcReady","chair","myCivil"}){
            Self();E(Ldfld,F("Civil.myTableController"));E(Ldfld,F("TableController."+f));
            if(f=="myCivil"){Self();E(Bne_Un,doneSeat);}
            else if(f=="chair"){E(Ldnull);E(Call,R("Object.op_Equality","UnityEngine.Object"));E(Brtrue,doneSeat);}
            else E(Brfalse,doneSeat);
        }
        Self();E(Ldfld,F("Civil.sitTimer"));E(Ldc_R4,0f);E(Ble_Un,doneSeat);
        Self();E(Ldfld,F("Civil.anim"));E(Ldstr,"sitbank");E(Callvirt,R("Animator.GetBool","(System.String)"));E(Brfalse,doneSeat);
        Self();E(Ldc_I4_1);E(Stfld,F("Civil.changeSitAnim"));
        var resume=Label();Self();E(Ldfld,F("Civil.computerisUnlocked"));E(Brtrue,resume);
        Self();E(Ldfld,F("Civil.sitTimer"));E(Ldc_R4,30f);E(Bne_Un,resume);
        Self();E(Call,M("Civil.sitcomputer"));E(Ret);
        Mark(resume);Copy(finishSeat,M("Civil.sitcomputer"),0x2a,0x56);
        Copy(finishSeat,M("Civil.sitcomputer"),0x14d,0x15e);Mark(doneSeat);
        var ask=New("Civil","QSAsk");il=ask.Body.Instructions;
        Temp(ask,mod.CorLibTypes.Single);Self();E(Ldfld,F("Civil.sitHour"));E(Stloc_0);
        Copy(ask,M("Civil.sitcomputer"),0xed,0x11e);E(Ret);
        var more=New("Civil","QSExtension");more.MethodSig.Params.Add(mod.CorLibTypes.Int32);il=more.Body.Instructions;
        Copy(more,M("Civil.Update"),0x9b5,0x9da);
        var standard=Label();var hours=Label();
        E(Ldarg_1);E(Ldc_I4,15);E(Bne_Un,standard);E(Ldc_R4,0.5f);E(Br,hours);
        Mark(standard);E(Ldarg_1);E(Conv_R4);E(Ldc_R4,25f);E(Div);Mark(hours);E(Ldarg_1);
        Copy(more,M("Civil.Update"),0x9de,0x9e8);E(Ret);
        var screen=New("TableController","QSDesktop");il=screen.Body.Instructions;
        Copy(screen,M("TableController.Approved"),0x21,0x4f);E(Ret);
        var pay=New("Civil","QSCheckout");il=pay.Body.Instructions;
        Copy(pay,M("Civil.getupcomputer"),0x158,0x192);E(Ret);
        var cash=New("Civil","QSCash");il=cash.Body.Instructions;
        Copy(cash,M("Civil.Update"),0x1621,0x16d5);il.Last().OpCode=Ret;
        var prep=New("Civil","QSPrepare");il=prep.Body.Instructions;
        Self();E(Call,R("MonoBehaviour.StopAllCoroutines"));
        foreach(var k in new[]{"Init","StopTraining","runnextposopener"}){
            Self();E(Ldstr,k);E(Call,R("MonoBehaviour.CancelInvoke","(System.String)"));
        }
        Copy(prep,M("Civil.SetCustomer"),0x31,0x4a);
        Copy(prep,M("Civil.SetCustomer"),0x6f,0x7a);
        Copy(prep,M("Civil.SetCustomer"),0x92,0xae);
        Copy(prep,M("Civil.SetCustomer"),0xe0,0xee);
        var fields=new[]{"sitTimer","maxSitTimer","sitHour","patientTimer","payedPrice","payTimeWaitingTimer","computerisUnlocked","sittedComputer","extraTime","reviewReason","sendHotReviewName"};
        foreach(var f in fields.Concat(new[]{"myEnum","myTableController","myAgent","speed","walkSpeed","stopSpeed","lastSitPcPos"}))Expose(F("Civil."+f));
        foreach(var f in new[]{"CivilManager.allCivils","CivilManager.shopisOpened","CivilManager.garageDoor","CivilManager.openCloseSwitch","CivilManager.payPoint","OpenCloseSwitch.switchOff","CustomerRequest.isExtraTime","CustomerRequest.extraTime","TableController.myCustomerRequest","TableManager.allTables","TableController.myCivil","TableController.used","TableController.pcReady","TableController.myComputerInfo","TableController.vr","TableController.console","TableController.chair","TableController.monitor"})Expose(F(f));
        var available=M("Civil.isCustomerAvailable");available.Access=MethodAttributes.Assembly;
        var busy=Flag("qsCafeLoading");
        foreach(bool reading in new[]{false,true}){
            var method=New("SaveManager",reading?"QSCafeLoad":"QSCafeWrite");il=method.Body.Instructions;
            var i=Temp(method,mod.CorLibTypes.Int32);var n=Temp(method,mod.CorLibTypes.Int32);
            var j=Temp(method,mod.CorLibTypes.Int32);var c=Temp(method,T("Civil").ToTypeSig());var t=Temp(method,T("TableController").ToTypeSig());
            var loop=Label();var next=Label();var test=Label();var isPay=Label();var common=Label();var end=new Instruction(Ret);
            Action<string> civil=f=>{E(Ldloc,c);E(Ldfld,F("Civil."+f));};
            Action<string> table=f=>{E(Ldloc,t);E(Ldfld,F("TableController."+f));};
            Action<Instruction> alive=fail=>{E(Ldloc,c);E(Brfalse,fail);E(Ldloc,c);E(Callvirt,R("Component.get_gameObject"));E(Callvirt,R("GameObject.get_activeInHierarchy"));E(Brfalse,fail);};
            if(!reading){
                Key("club25");CM();E(Ldfld,F("CivilManager.shopisOpened"));E(Call,R("FBPP.SetInt"));
                Zero(n);Zero(i);E(Br,test);Mark(loop);Crowd();E(Ldloc,i);E(Ldelem_Ref);E(Stloc,c);alive(next);
                civil("myEnum");E(Ldc_I4_8);E(Beq,isPay);civil("myEnum");E(Ldc_I4_7);E(Bne_Un,next);
                civil("myTableController");E(Stloc,t);E(Ldloc,t);E(Brfalse,next);
                table("vr");E(Brtrue,next);table("console");E(Brtrue,next);
                foreach(string a in new[]{"x","y","z"}){CK(n,a);Pos(t);E(Ldfld,R("Vector3."+a));E(Call,R("FBPP.SetFloat"));}
                foreach(string a in new[]{"x","y","z"}){CK(n,"exit"+a);civil("lastSitPcPos");E(Ldfld,R("Vector3."+a));E(Call,R("FBPP.SetFloat"));}
                var noExtra=Label();CK(n,"extend");E(Ldc_I4_0);E(Call,R("FBPP.SetInt"));
                table("myCustomerRequest");E(Ldnull);E(Call,R("Object.op_Equality","UnityEngine.Object"));E(Brtrue,noExtra);
                table("myCustomerRequest");E(Ldfld,F("CustomerRequest.isExtraTime"));E(Brfalse,noExtra);
                CK(n,"extend");table("myCustomerRequest");E(Ldfld,F("CustomerRequest.extraTime"));E(Call,R("FBPP.SetInt"));
                Mark(noExtra);E(Br,common);Mark(isPay);civil("payedPrice");E(Ldc_R4,0f);E(Ble_Un,next);
                CK(n,"cash");civil("speed");civil("stopSpeed");E(Ceq);E(Call,R("FBPP.SetInt"));
                Mark(common);CK(n,"index");E(Ldloc,i);E(Call,R("FBPP.SetInt"));
                CK(n,"mode");civil("myEnum");E(Call,R("FBPP.SetInt"));
                foreach(var f in fields){
                    CK(n,f);civil(f);var ty=F("Civil."+f).FieldType.ElementType;
                    if(ty==ElementType.String){E(Ldstr,"");E(Call,R("String.Concat","(System.String,System.String)"));}
                    E(Call,R("FBPP.Set"+(ty==ElementType.String?"String":ty==ElementType.R4?"Float":"Int")));
                }
                Inc(n);Mark(next);Inc(i);Mark(test);E(Ldloc,i);Crowd();E(Ldlen);E(Conv_I4);E(Blt,loop);
                Key("clients25");E(Ldloc,n);E(Call,R("FBPP.SetInt"));Mark(end);
            }else{
                Self();E(Ldfld,busy);E(Brfalse,end);Self();E(Ldc_I4_0);E(Stfld,busy);
                Key("club25");E(Call,R("FBPP.HasKey"));E(Brfalse,end);
                var finish=Label();var failed=Label();var hadError=Temp(method,mod.CorLibTypes.Int32);Zero(hadError);
                Zero(n);E(Br,test);Mark(loop);
                // Prefer original scene index. Some graphics settings activate a random subset.
                var found=Label();var scan=Label();var advance=Label();var attempt=Label();
                CI(n,"index");E(Stloc,i);E(Ldc_I4_M1);E(Stloc,j);E(Br,attempt);
                Mark(scan);E(Ldloc,j);E(Stloc,i);Mark(attempt);
                E(Ldloc,i);Crowd();E(Ldlen);E(Conv_I4);E(Bge_Un,failed);
                Crowd();E(Ldloc,i);E(Ldelem_Ref);E(Stloc,c);alive(advance);
                E(Ldloc,c);E(Callvirt,available);E(Brtrue,found);Mark(advance);Inc(j);E(Br,scan);Mark(found);
                CI(n,"mode");E(Ldc_I4_8);E(Beq,isPay);
                CI(n,"mode");E(Ldc_I4_7);E(Bne_Un,failed);
                var seek=Label();var skip=Label();var match=Label();Zero(j);Mark(seek);
                E(Ldloc,j);Tables();E(Callvirt,ListRef("TableController","get_Count"));E(Bge,failed);
                Tables();E(Ldloc,j);E(Callvirt,ListRef("TableController","get_Item"));E(Stloc,t);
                E(Ldloc,t);E(Ldnull);E(Call,R("Object.op_Equality","UnityEngine.Object"));E(Brtrue,skip);
                table("used");E(Brtrue,skip);table("pcReady");E(Brfalse,skip);
                table("vr");E(Brtrue,skip);table("console");E(Brtrue,skip);
                foreach(string f in new[]{"chair","monitor","myComputerInfo"}){table(f);E(Ldnull);E(Call,R("Object.op_Equality","UnityEngine.Object"));E(Brtrue,skip);}
                Pos(t);foreach(string a in new[]{"x","y","z"})CF(n,a);
                E(Newobj,R("Vector3..ctor","Single,System.Single,System.Single"));E(Call,R("Vector3.Distance"));E(Ldc_R4,0.35f);E(Blt,match);
                Mark(skip);Inc(j);E(Br,seek);Mark(match);
                E(Ldloc,c);E(Callvirt,prep);
                E(Ldloc,c);E(Ldloc,t);E(Stfld,F("Civil.myTableController"));
                E(Ldloc,t);E(Ldloc,c);E(Stfld,F("TableController.myCivil"));E(Ldloc,t);E(Ldc_I4_1);E(Stfld,F("TableController.used"));
                E(Ldloc,c);civil("walkSpeed");E(Stfld,F("Civil.speed"));E(Br,common);
                Mark(isPay);CF(n,"payedPrice");E(Ldc_R4,0f);E(Ble_Un,failed);E(Ldloc,c);E(Callvirt,prep);
                Mark(common);
                foreach(var f in fields.Where(x=>x!="sittedComputer")){
                    E(Ldloc,c);var ty=F("Civil."+f).FieldType.ElementType;
                    if(ty==ElementType.String){CK(n,f);E(Ldstr,"");E(Call,R("FBPP.GetString"));}
                    else if(ty==ElementType.R4)CF(n,f);else CI(n,f);
                    E(Stfld,F("Civil."+f));
                }
                var pc=Label();CI(n,"mode");E(Ldc_I4_7);E(Beq,pc);
                E(Ldloc,c);E(Callvirt,pay);CI(n,"cash");E(Brfalse,next);
                civil("myAgent");CM();E(Ldfld,F("CivilManager.payPoint"));E(Callvirt,R("Transform.get_position"));E(Callvirt,R("NavMeshAgent.Warp"));E(Brfalse,next);
                E(Ldloc,c);E(Callvirt,cash);E(Br,next);
                Mark(pc);CI(n,"sittedComputer");E(Brfalse,next);
                E(Ldloc,c);E(Callvirt,sit);
                // Return to the saved walkable point when the client stands up.
                E(Ldloc,c);foreach(string a in new[]{"x","y","z"})CF(n,"exit"+a);
                E(Newobj,R("Vector3..ctor","Single,System.Single,System.Single"));E(Stfld,F("Civil.lastSitPcPos"));
                var unlocked=Label();civil("computerisUnlocked");E(Brtrue,unlocked);
                var askNow=Label();civil("sitTimer");E(Ldc_R4,30f);E(Bne_Un,askNow);
                E(Br,next);
                Mark(askNow);E(Ldloc,c);E(Callvirt,ask);E(Br,next);
                Mark(unlocked);E(Ldloc,t);E(Callvirt,screen);CI(n,"extend");E(Brfalse,next);
                E(Ldloc,c);CI(n,"extend");E(Callvirt,more);E(Br,next);
                Mark(failed);E(Ldc_I4_1);E(Stloc,hadError);Mark(next);Inc(n);Mark(test);
                E(Ldloc,n);Crowd();E(Ldlen);E(Conv_I4);E(Bge,finish);
                E(Ldloc,n);Key("clients25");E(Ldc_I4_0);E(Call,R("FBPP.GetInt"));E(Blt,loop);
                Mark(finish);var closed=Label();Key("club25");E(Ldc_I4_0);E(Call,R("FBPP.GetInt"));E(Brfalse,closed);
                CM();E(Ldfld,F("CivilManager.garageDoor"));E(Ldstr,"open");E(Ldc_I4_1);E(Callvirt,R("Animator.SetBool","System.String"));
                CM();E(Ldfld,F("CivilManager.openCloseSwitch"));E(Ldc_I4_0);E(Stfld,F("OpenCloseSwitch.switchOff"));
                CM();E(Callvirt,M("CivilManager.OpenShop"));
                Mark(closed);E(Ldloc,hadError);E(Brfalse,end);Msg("QuickSave: не все клиенты восстановлены. Не перезаписывай сейв.");Mark(end);
            }
            method.Body.SimplifyBranches();method.Body.OptimizeBranches();
            il=new List<Instruction>();Self();
            if(reading){
                E(Ldc_I4_1);E(Stfld,busy);Self();E(Ldstr,"QSCafeLoad");E(Ldc_R4,2f);E(Call,R("MonoBehaviour.Invoke","(System.String,System.Single)"));
                InsertBefore(load,load.Body.Instructions.Last());
            }else{
                E(Call,method);InsertBefore(write,write.Body.Instructions.Single(x=>x.Operand==R("FBPP.Save")));
            }
        }
        il=new List<Instruction>();Self();E(Ldc_I4_0);E(Stfld,busy);
        foreach(string k in new[]{"club25","clients25"}){Key(k);E(Call,R("FBPP.DeleteKey"));}
        InsertBefore(save,save.Body.Instructions.First());
        il=new List<Instruction>();Self();E(Ldfld,busy);E(Brfalse,write.Body.Instructions.First());Msg("QuickSave: дождись загрузки кафе и нажми F5 ещё раз.");E(Ret);
        InsertBefore(write,write.Body.Instructions.First());
    }
    static void Patch(){
        // Preserve the actual offer flag across quick loads. Vanilla sets it
        // unconditionally for stages 1..6, assuming the save came from sleep.
        var begLoad=M("Beggar.Load");
        var bi=begLoad.Body.Instructions;
        var enable=bi.Single(i=>i.Offset==100-12);
        if(enable.OpCode!=Ldc_I4_1 || bi[bi.IndexOf(enable)-1].Operand!=F("Beggar.questMark"))
            throw new Exception("Unexpected Beggar.Load layout");
        enable.OpCode=Ldstr;enable.Operand="ICS2.F5.v2.beggarOffer";
        int idx=bi.IndexOf(enable);
        bi.Insert(++idx,new Instruction(Ldc_I4_1));
        bi.Insert(++idx,new Instruction(Call,R("FBPP.GetInt")));
        begLoad.Body.SimplifyBranches();begLoad.Body.OptimizeBranches();
        var pending=Flag("qsPending");var hidden=Flag("qsHideClock");var ready=Flag("qsReady");
        var save=M("SaveManager.Save");var load=M("SaveManager.Load");
        var update=M("SaveManager.Update");var emp=New("Employee","QSWrite");
        // Only persist employment. Skip end-of-day actions.
        Copy(emp,M("Employee.DailyEmployeeCheckAndSave"),146-12,261-12);
        var bill=M("BillManager.SaveCompleted");bill.Access=MethodAttributes.Assembly;
        var anim=M("GameManager.opensaveanim");anim.Access=MethodAttributes.Assembly;
        var write=New("SaveManager","QSWrite");
        foreach(var v in save.Body.Variables)write.Body.Variables.Add(new Local(v.Type));
        il=write.Body.Instructions;
        Copy(write,save,0,164-12);
        il.Single(i=>i.Operand==M("Employee.DailyEmployeeCheckAndSave")).Operand=emp;
        Copy(write,save,175-12,186-12);
        Copy(write,save,213-12,352-12);
        il.Single(i=>i.Operand==M("BillManager.Save")).Operand=bill;
        Expose(F("FirstPersonController.m_cameraController"));
        foreach(var axis in new[]{"yaw","pitch","desiredYaw","desiredPitch"})Expose(F("CameraController.m_"+axis));
        var fallback=Label();var commit=Label();
        Key("valid");E(Ldc_I4_0);E(Call,R("FBPP.SetInt"));
        CC();E(Brfalse,fallback);CC();E(Callvirt,R("CharacterController.get_isGrounded"));E(Brfalse,fallback);
        Player();E(Ldfld,F("PlayerRay.fpsController"));E(Brfalse,fallback);Camera();E(Brfalse,fallback);
        foreach(var axis in new[]{"x","y","z"}){
            Key(axis);CC();E(Callvirt,R("Component.get_transform"));E(Callvirt,R("Transform.get_position"));
            E(Ldfld,R("Vector3."+axis));E(Call,R("FBPP.SetFloat"));
        }
        foreach(var axis in new[]{"yaw","pitch"}){
            Key(axis);Camera();E(Ldfld,F("CameraController.m_"+axis));E(Call,R("FBPP.SetFloat"));
        }
        Key("valid");E(Ldc_I4_1);E(Call,R("FBPP.SetInt"));E(Br,commit);
        Mark(fallback);Mark(commit);
        Key("beggarOffer");Self();E(Ldfld,F("SaveManager.gameManager"));E(Ldfld,F("GameManager.beggar"));
        E(Ldfld,F("Beggar.questMark"));E(Callvirt,R("GameObject.get_activeSelf"));E(Call,R("FBPP.SetInt"));
        E(Call,R("FBPP.Save"));
        Self();E(Ldfld,F("SaveManager.gameManager"));E(Callvirt,anim);E(Ret);
        // The regular bed and exhaustion paths invalidate the quick position.
        il=new List<Instruction>();Key("valid");E(Ldc_I4_0);E(Call,R("FBPP.SetInt"));
        Key("beggarOffer");E(Call,R("FBPP.DeleteKey"));
        foreach(var i in il.Reverse())save.Body.Instructions.Insert(0,i);
        il=load.Body.Instructions;il.RemoveAt(il.Count-1);
        Self();Key("valid");E(Ldc_I4_0);E(Call,R("FBPP.GetInt"));E(Ldc_I4_1);E(Ceq);E(Stfld,pending);E(Ret);
        var check=M("SaveManager.checkgameisloaded");
        il=check.Body.Instructions;var last=il.Last();last.OpCode=Ldarg_0;E(Ldc_I4_1);E(Stfld,ready);E(Ret);
        il=update.Body.Instructions;il.Clear();
        var done=new Instruction(Ret);var keys=Label();var active=Label();
        Self();E(Ldfld,ready);E(Brfalse,done);
        E(Ldc_I4,287);E(Call,R("Input.GetKeyDown","KeyCode"));E(Brfalse,active);
        Self();Self();E(Ldfld,hidden);E(Ldc_I4_0);E(Ceq);E(Stfld,hidden);Mark(active);
        Self();E(Ldfld,pending);E(Brfalse,keys);
        foreach(int k in new[]{304,303}){
            var next=Label();E(Ldc_I4,k);E(Call,R("Input.GetKey","KeyCode"));E(Brfalse,next);
            Self();E(Ldc_I4_0);E(Stfld,pending);E(Ret);Mark(next);
        }
        Mark(keys);Self();E(Ldfld,F("SaveManager.gameManager"));E(Ldfld,F("GameManager.gamePaused"));E(Brtrue,done);
        Player();E(Brfalse,done);Player();E(Ldfld,F("PlayerRay.freezed"));E(Brtrue,done);
        var press=Label();Self();E(Ldfld,pending);E(Brfalse,press);
        Self();E(Ldc_I4_0);E(Stfld,pending);
        CC();E(Brfalse,done);Player();E(Ldfld,F("PlayerRay.fpsController"));E(Brfalse,done);Camera();E(Brfalse,done);
        // Read all coordinates before disabling collisions.
        var vec=new Local(R("Transform.get_position").MethodSig.RetType);update.Body.Variables.Add(vec);
        Read("x");Read("y");Read("z");E(Newobj,R("Vector3..ctor","Single,System.Single,System.Single"));E(Stloc,vec);
        CC();E(Ldc_I4_0);E(Callvirt,R("Collider.set_enabled"));
        CC();E(Callvirt,R("Component.get_transform"));E(Ldloc,vec);E(Callvirt,R("Transform.set_position"));
        CC();E(Ldc_I4_1);E(Callvirt,R("Collider.set_enabled"));
        foreach(var axis in new[]{"yaw","pitch"}){
            Camera();Read(axis);E(Stfld,F("CameraController.m_"+axis));
            Camera();Read(axis);E(Stfld,F("CameraController.m_desired"+(axis=="yaw"?"Yaw":"Pitch")));
        }
        E(Ret);Mark(press);E(Ldc_I4,286);E(Call,R("Input.GetKeyDown","KeyCode"));E(Brfalse,done);
        Self();E(Call,write);Mark(done);
        var hud=New("SaveManager","OnGUI");il=hud.Body.Instructions;
        var end=new Instruction(Ret);Self();E(Ldfld,ready);E(Brfalse,end);Self();E(Ldfld,hidden);E(Brtrue,end);
        Self();E(Ldfld,F("SaveManager.gameManager"));E(Ldfld,F("GameManager.gamePaused"));E(Brtrue,end);
        var currentPC=F("PlayerRay.currentPlayerComputer");Expose(currentPC);
        var inPC=F("PlayerComputer.enterPc");Expose(inPC);
        var drawClock=Label();
        Player();E(Ldnull);E(Call,R("Object.op_Equality","UnityEngine.Object"));E(Brtrue,drawClock);
        Player();E(Ldfld,currentPC);E(Ldnull);E(Call,R("Object.op_Equality","UnityEngine.Object"));E(Brtrue,drawClock);
        Player();E(Ldfld,currentPC);E(Ldfld,inPC);E(Brtrue,end);
        Mark(drawClock);
        var styleType=R("GUISkin.get_label").MethodSig.RetType;
        var style=new FieldDefUser("qsClockStyle",new FieldSig(styleType),FieldAttributes.Private|FieldAttributes.NotSerialized);
        T("SaveManager").Fields.Add(style);
        var font=R("Text.get_font","UnityEngine.UI.Text::");
        var sizeSetter=new MemberRefUser(mod,"set_fontSize",MethodSig.CreateInstance(mod.CorLibTypes.Void,mod.CorLibTypes.Int32),styleType.ToTypeDefOrRef());
        var fontSetter=new MemberRefUser(mod,"set_font",MethodSig.CreateInstance(mod.CorLibTypes.Void,font.MethodSig.RetType),styleType.ToTypeDefOrRef());
        var face=F("GameManager.totalunusedabilitypointTxt");Expose(face);
        var objectives=F("GameManager.objectiveHelper");Expose(objectives);
        Action gm=()=>{Self();E(Ldfld,F("SaveManager.gameManager"));};
        Action st=()=>{Self();E(Ldfld,style);};
        var styled=Label();st();E(Brtrue,styled);
        Self();E(Call,R("GUI.get_skin"));E(Callvirt,R("GUISkin.get_label"));E(Newobj,R("GUIStyle..ctor","(UnityEngine.GUIStyle)"));E(Stfld,style);
        st();E(Ldc_I4_5);E(Callvirt,R("GUIStyle.set_alignment"));
        gm();E(Ldfld,face);E(Ldnull);E(Call,R("Object.op_Equality","UnityEngine.Object"));E(Brtrue,styled);
        st();gm();E(Ldfld,face);E(Callvirt,font);E(Callvirt,fontSetter);
        Mark(styled);
        var size=Temp(hud,mod.CorLibTypes.Single);var y=Temp(hud,mod.CorLibTypes.Single);var time=Temp(hud,mod.CorLibTypes.String);
        st();E(Call,R("Screen.get_height"));E(Ldc_I4,30);E(Div);E(Ldc_I4,26);E(Ldc_I4,72);E(Call,R("Mathf.Clamp","(System.Int32,System.Int32,System.Int32)"));E(Dup);E(Conv_R4);E(Stloc,size);E(Callvirt,sizeSetter);
        var top=Label();E(Ldloc,size);E(Ldc_R4,0.4f);E(Mul);E(Stloc,y);
        gm();E(Ldfld,objectives);E(Ldnull);E(Call,R("Object.op_Equality","UnityEngine.Object"));E(Brtrue,top);
        gm();E(Ldfld,objectives);E(Callvirt,R("Component.get_gameObject"));E(Callvirt,R("GameObject.get_activeInHierarchy"));E(Brfalse,top);
        E(Call,R("Screen.get_height"));E(Conv_R4);E(Ldc_R4,0.1f);E(Mul);E(Stloc,y);Mark(top);
        foreach(var part in new[]{"Hours","Minutes"}){
            if(part=="Minutes")E(Ldstr,":");
            Self();E(Ldfld,F("SaveManager.enviro"));E(Ldfld,F("EnviroSky.GameTime"));E(Ldflda,F("EnviroTime."+part));
            E(Ldstr,"D2");E(Call,R("Int32.ToString","(System.String)"));
        }
        E(Call,R("String.Concat","(System.String,System.String,System.String)"));E(Stloc,time);
        // Second foreground pass strengthens the textured digits.
        foreach(bool shadow in new[]{true,false,false}){
            st();E(Callvirt,R("GUIStyle.get_normal"));
            foreach(float col in shadow?new[]{0.05f,0.035f,0.01f,0.92f}:new[]{1f,0.92f,0.34f,1f})E(Ldc_R4,col);
            E(Newobj,R("Color..ctor","UnityEngine.Color::.ctor(System.Single,System.Single,System.Single,System.Single)"));E(Callvirt,R("GUIStyleState.set_textColor"));
            E(Call,R("Screen.get_width"));E(Conv_R4);E(Ldloc,size);E(Ldc_R4,shadow?5.75f:5.8f);E(Mul);E(Sub);
            E(Ldloc,y);if(shadow){E(Ldloc,size);E(Ldc_R4,0.075f);E(Mul);E(Add);}
            E(Ldloc,size);E(Ldc_R4,5f);E(Mul);E(Ldloc,size);E(Ldc_R4,1.6f);E(Mul);
            E(Newobj,R("Rect..ctor","Single,System.Single,System.Single,System.Single"));
            E(Ldloc,time);st();E(Call,R("GUI.Label","Rect,System.String,UnityEngine.GUIStyle)"));
        }
        Mark(end);
        Delivery(write,load,save);Power(write,load,save);Tutorial();Cafe(write,load,save);
        foreach(var m in new[]{write,emp,hud,update,save,load,check}) {m.Body.SimplifyBranches();m.Body.OptimizeBranches();}
    }
    static string Hash(byte[] data){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(data)).Replace("-","").ToLowerInvariant();}
    static void Main(string[] args){
        try{
            string file=args.Length>0?args[0]:"Assembly-CSharp.dll";
            var data=File.ReadAllBytes(file);
            if(Hash(data)=="c9aba9692406b11a1d6152e9585036417e97d6f1ecee22bf821585db76ab82e5"){
                Buffer.BlockCopy(data,3043328,data,3042816,1536);Array.Resize(ref data,3044352);
                data[157]=108;data[384]=216;data[385]=107;data[393]=108;data[437]=110;data[477]=114;
                data[1345130]=136;data[1345131]=124;data[1345132]=7;
            }
            if(Hash(data)!="1cc4cf95ba73a02d6ce61fb8f098a18f16bb0bb9482963e864be5469bae8912d")
                throw new Exception("Unsupported DLL. Use the original Steam 1.2.5 file or QuickSave v1.");
            mod=ModuleDefMD.Load(data);refs=mod.GetMemberRefs().ToList();Patch();
            var dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"QuickSave_v2_5_3");
            Directory.CreateDirectory(dir);var dest=Path.Combine(dir,"Assembly-CSharp.dll");
            using(var stream=new MemoryStream()){
                mod.Write(stream);var bytes=stream.ToArray();
                using(var verify=ModuleDefMD.Load(bytes))if(verify.Find("SaveManager",false).FindMethod("QSWrite")==null)throw new Exception("Verification failed");
                using(var output=File.Open(dest,FileMode.CreateNew,FileAccess.Write))output.Write(bytes,0,bytes.Length);
                Console.WriteLine("OK: "+dest+"\nSHA256: "+Hash(bytes));
            }
        }catch(Exception ex){Console.WriteLine("ERROR: "+ex.Message);Environment.ExitCode=1;}
        if(!Console.IsInputRedirected){Console.WriteLine("Press Enter to close.");Console.ReadLine();}
    }
}
