using System.Collections;
using UnityEngine;
using Blooddeep.Combat;

namespace BloodDeep.Afonso
{
    internal static class HunterRescue
    {
        public static IEnumerator Play(BrenusMovement brenus, CastleMonster count, Camera cam)
        {
            var idle = Resources.Load<Sprite>("HunterIdle");
            var aim = Resources.Load<Sprite>("HunterAim");
            var bolt = Resources.Load<Sprite>("SilverBolt");
            if (!idle || !aim || !bolt)
            {
                Debug.LogWarning("Missing hunter art. Continuing the Count's escape.");
                yield return count.Escape();
                yield break;
            }
            var sound = brenus.GetComponent<RouteDetails>();
            var player = brenus.transform;
            var start = player.position;
            var rotation = player.rotation;
            var boss = count.transform;
            var target = boss.position;
            var view = cam.transform.position;
            float zoom = cam.orthographicSize;
            var scene = new GameObject("Hunter rescue");
            SpriteRenderer Art(string name, Sprite sprite, int layer)
            {
                var art = new GameObject(name).AddComponent<SpriteRenderer>();
                art.transform.SetParent(scene.transform,false);
                art.sprite = sprite;
                art.sortingOrder = layer;
                return art;
            }
            var hunter = Art("Hunter", idle, 14);
            var shot = Art("Silver bolt", bolt, 35);
            shot.enabled = false;
            var stop = start + new Vector3(-1.42f,.24f);
            var entry = start + Vector3.left * (zoom * cam.aspect + 2);
            var lowered = start + new Vector3(-.18f,-.39f);
            var wide = view + Vector3.left * .78f;
            try
            {
                sound?.Cue("Impact");
                for(float t=0;t<1;t+=Time.deltaTime/.72f)
                {
                    float f = Mathf.SmoothStep(0,1,t);
                    float hurt = Mathf.SmoothStep(0,1,t*3);
                    player.position = Vector3.Lerp(start,lowered,hurt);
                    player.rotation = rotation * Quaternion.Euler(0,0,42*hurt);
                    cam.transform.position = Vector3.Lerp(view,wide,f);
                    cam.orthographicSize = zoom + .55f*f;
                    float step = Mathf.Clamp01((t-.17f)/.83f);
                    hunter.transform.position = Vector3.Lerp(entry,stop,1-(1-step)*(1-step))
                        + Vector3.up * (.1f*Mathf.Abs(Mathf.Sin(step*3*Mathf.PI)));
                    yield return null;
                }
                hunter.transform.position = stop;
                hunter.sprite = aim;
                yield return new WaitForSeconds(.29f);
                var from = stop + new Vector3(.67f,.66f);
                var hit = count.Art.bounds.center + Vector3.up*.15f;
                shot.transform.right = hit-from;
                shot.enabled = true;
                sound?.Cue("Rush");
                for(float t=0;t<1;t+=Time.deltaTime/.19f)
                {
                    shot.transform.position = Vector3.Lerp(from,hit,t);
                    hunter.transform.position = stop - Vector3.right*(.115f*Mathf.Sin(t*Mathf.PI));
                    yield return null;
                }
                shot.enabled = false;
                sound?.Cue("Impact");
                var sparks = new SpriteRenderer[9];
                for(int i=0;i<sparks.Length;i++)
                {
                    sparks[i] = Art("Silver spark",bolt,36);
                    sparks[i].transform.rotation = Quaternion.Euler(0,0,i*40);
                }
                for(float t=0;t<1;t+=Time.deltaTime/.34f)
                {
                    boss.position = target + Vector3.right*(.53f*Mathf.SmoothStep(0,1,t*2));
                    count.Art.color = Color.Lerp(new Color(1,.17f,.14f),Color.white,t);
                    cam.transform.position = wide + Vector3.right*(.08f*Mathf.Sin(t*24)*(1-t));
                    foreach(var spark in sparks)
                    {
                        spark.transform.position = hit + spark.transform.right*(.12f+.95f*t);
                        spark.transform.localScale = new Vector3(.58f*(1-t),.65f,1);
                        spark.color = new Color(1,1,1,1-t);
                    }
                    yield return null;
                }
                count.Art.color = Color.white;
                hunter.sprite = idle;
                yield return count.Escape();
                for(float t=0;t<1;t+=Time.deltaTime/.6f)
                {
                    float f = Mathf.SmoothStep(0,1,t);
                    player.position = Vector3.Lerp(lowered,start,f);
                    player.rotation = Quaternion.Slerp(rotation*Quaternion.Euler(0,0,42),rotation,f);
                    hunter.transform.position = stop + Vector3.left*(f*2);
                    hunter.color = new Color(1,1,1,1-f);
                    yield return null;
                }
            }
            finally
            {
                if(player){player.position=start; player.rotation=rotation;}
                if(scene)Object.Destroy(scene);
                // CastleEncounters blends the widened shot back to exploration.
            }
        }
    }
}
