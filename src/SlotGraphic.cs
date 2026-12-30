using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace AE {
    // Native cell pictures behind the empty slots of the player's inventory. One tiled
    // image covers a run of neighbouring cells, without any input handler.
    public sealed class SlotGraphic:MonoBehaviour {
        SlotLayout layout;
        bool[] cells;
        readonly List<Image> runs=new List<Image>();
        internal static SlotGraphic Create(RectTransform host){
            var go=new GameObject("AE-SlotPlate",typeof(RectTransform));
            go.layer=host.gameObject.layer;
            var r=(RectTransform)go.transform;
            r.SetParent(host,false);r.localScale=Vector3.one;
            r.pivot=r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);
            return go.AddComponent<SlotGraphic>();
        }
        internal void PlayerStorage(StorageComponent bag,int columns){
            int size=Math.Min(bag.size,bag.grids.Length);
            bool changed=cells==null || cells.Length!=size || layout.Columns!=columns;
            if(changed){
                cells=new bool[size];layout=SlotLayout.Player(columns,size);
                ((RectTransform)transform).sizeDelta=new Vector2(layout.Width,layout.Height);
            }
            for(int i=0;i<size;i++){
                var cell=bag.grids[i];
                bool draw=SlotLayout.DrawEmpty(i,size,cell.count,cell.filter);
                if(cells[i]!=draw){cells[i]=draw;changed=true;}
            }
            if(!changed)return;
            int n=0;
            foreach(var run in SlotLayout.Runs(cells,columns)){
                if(n==runs.Count)runs.Add(Skin.Cells(transform));
                var r=runs[n++].rectTransform;r.gameObject.SetActive(true);
                r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);
                r.anchoredPosition=new Vector2(run[0]*layout.Pitch,-run[1]*layout.Pitch);
                r.sizeDelta=new Vector2(run[2]*layout.Pitch,layout.Pitch);
            }
            for(;n<runs.Count;n++)runs[n].gameObject.SetActive(false);
        }
    }
    public sealed partial class Plugin {
        static readonly FieldInfo GridStorage=typeof(UIStorageGrid).GetField("storage",BindingFlags.Instance|BindingFlags.NonPublic);
        readonly Dictionary<UIStorageGrid,SlotGraphic> trays=new Dictionary<UIStorageGrid,SlotGraphic>();
        UIStorageGrid[] nativeGrids;
        float nextPlateScan,nextTrayRefresh;
        bool noPlates;
        void FreeTrays(){
            foreach(var view in trays.Values)if(view!=null)Destroy(view.gameObject);
            trays.Clear();nativeGrids=null;nextPlateScan=nextTrayRefresh=0;noPlates=false;
        }
        void RefreshTrays(UIGame ui){
            if(noPlates || Time.unscaledTime<nextTrayRefresh)return;
            nextTrayRefresh=Time.unscaledTime+.12f;
            try {
                if(nativeGrids==null || Time.unscaledTime>=nextPlateScan) {
                    var found=new HashSet<UIStorageGrid>();
                    if(ui.windowGroup!=null)
                        foreach(var g in ui.windowGroup.GetComponentsInChildren<UIStorageGrid>(true))found.Add(g);
                    found.Add(ui.inventoryWindow.inventory);
                    if(ui.assemblerWindow!=null){found.Add(ui.assemblerWindow.playerInventory);found.Add(ui.assemblerWindow.uiPlayerInventory);}
                    if(ui.minerWindow!=null)found.Add(ui.minerWindow.playerInventory);
                    nativeGrids=new UIStorageGrid[found.Count];found.CopyTo(nativeGrids);
                    nextPlateScan=Time.unscaledTime+5f;
                }
                var bag=GameMain.mainPlayer.package;
                foreach(var g in nativeGrids){
                    if(g==null || !g.isActiveAndEnabled)continue;
                    SlotGraphic layer;trays.TryGetValue(g,out layer);
                    var bound=GridStorage==null?null:GridStorage.GetValue(g) as StorageComponent;
                    bool playerView=bound!=null?object.ReferenceEquals(bound,bag):
                        g==ui.inventoryWindow.inventory ||
                        (ui.assemblerWindow!=null && (g==ui.assemblerWindow.playerInventory || g==ui.assemblerWindow.uiPlayerInventory)) ||
                        (ui.minerWindow!=null && g==ui.minerWindow.playerInventory);
                    if(!playerView||bag==null||bag.grids==null||g.colCount<1||bag.size<=0){
                        if(layer!=null)layer.gameObject.SetActive(false);
                        continue;
                    }
                    RectTransform host=g.contentRect!=null?g.contentRect:g.rectTrans;
                    if(host==null || !host.gameObject.activeInHierarchy)continue;
                    var grid=SlotLayout.Player(g.colCount,bag.size);
                    // Do not paint over a compact display or another mod's resized layout.
                    if(Math.Abs(host.rect.width-grid.Width)>12 || Math.Abs(host.rect.height-grid.Height)>12)
                        host=g.rectTrans;
                    if(host==null || Math.Abs(host.rect.width-grid.Width)>12 || Math.Abs(host.rect.height-grid.Height)>12){
                        if(layer!=null)layer.gameObject.SetActive(false);
                        continue;
                    }
                    if(layer==null || layer.transform.parent!=host){
                        if(layer!=null)Destroy(layer.gameObject);
                        layer=SlotGraphic.Create(host);trays[g]=layer;
                        if(g.iconImage!=null && g.iconImage.transform.parent==host)
                            layer.transform.SetSiblingIndex(g.iconImage.transform.GetSiblingIndex());
                        Logger.LogInfo("AE | inventory tray "+g.name+" "+grid.Columns+"x"+grid.Rows);
                    }
                    if(!layer.gameObject.activeSelf)layer.gameObject.SetActive(true);
                    layer.PlayerStorage(bag,g.colCount);
                }
            }catch(Exception ex){
                FreeTrays();noPlates=true;
                Logger.LogWarning("AE inventory backplates: "+ex.Message);
            }
        }
    }
}
