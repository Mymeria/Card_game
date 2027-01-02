using BG_Games.Card_Game_Core.Cards.Info;
using UnityEngine;

namespace Barco
{
    public sealed class AbismoCofre : MonoBehaviour
    {
        private readonly Material[] capas = new Material[3];
        private ParticleSystem chispas;
        private float inicio, cierre = -1;
        private static readonly int Brillo = Shader.PropertyToID("_Brillo");

        public static AbismoCofre Crear(BarcoEstacion cofre, CardRarity rareza)
        {
            var fx = new GameObject("Abismo del cofre").AddComponent<AbismoCofre>();
            fx.transform.SetParent(cofre.transform,false);
            var caja = cofre.GetComponent<BoxCollider>();
            fx.transform.localPosition = caja.center + Vector3.up*(caja.size.y*.042f);
            fx.transform.localRotation = Quaternion.Euler(0,180,0);
            fx.Iniciar(rareza,caja.size);
            return fx;
        }

        private void Iniciar(CardRarity rareza, Vector3 tam)
        {
            inicio = Time.unscaledTime;
            Color tinta = rareza switch
            {
                CardRarity.Legendary => new Color(1,.46f,.035f),
                CardRarity.Epic => new Color(.65f,.105f,1),
                CardRarity.Rare => new Color(.045f,.5f,1),
                _ => new Color(.84f,.78f,.64f)
            };
            var shader = Resources.Load<Shader>("AbismoCofre");
            for(int i=0;i<capas.Length;i++)
            {
                capas[i] = new Material(shader) { renderQueue=2950+i };
                capas[i].SetFloat("_Modo",i);
                capas[i].SetColor("_Tinta",tinta);
                capas[i].SetFloat(Brillo,0);
            }
            // Superficie interior extraída del FBX en coordenadas locales del cofre.
            var pozo = new GameObject("Garganta", typeof(MeshFilter), typeof(MeshRenderer));
            pozo.transform.SetParent(transform, false);
            pozo.transform.SetPositionAndRotation(transform.parent.position, transform.parent.rotation);
            pozo.GetComponent<MeshFilter>().sharedMesh = Resources.Load<Mesh>("InteriorCofre");
            var pared = pozo.GetComponent<MeshRenderer>();
            pared.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pared.sharedMaterial = capas[0];
            Plano("Resplandor",1,new Vector3(tam.x,1.27f,1),Vector3.up*.555f,0);

            var go = new GameObject("Destellos");
            go.transform.SetParent(transform,false);
            go.transform.localRotation=Quaternion.Euler(-90,0,0);
            chispas=go.AddComponent<ParticleSystem>();
            chispas.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=chispas.main;
            main.useUnscaledTime=true;
            main.startLifetime=new ParticleSystem.MinMaxCurve(.65f,1.64f);
            main.startSize=new ParticleSystem.MinMaxCurve(.023f,.105f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(.36f,1.04f);
            main.maxParticles=128;
            var emision=chispas.emission;
            emision.rateOverTime=42;
            var forma=chispas.shape;
            forma.shapeType=ParticleSystemShapeType.Box;
            forma.scale=new Vector3(tam.x*.69f,tam.z*.57f,.035f);
            forma.randomDirectionAmount=.16f;
            var vida=chispas.colorOverLifetime;
            vida.enabled=true;
            var color=new Gradient();
            color.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.12f),new GradientAlphaKey(1,.5f),new GradientAlphaKey(0,1)});
            vida.color=color;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial=capas[2];
            chispas.Play();
            chispas.Emit(32);
        }

        private void Plano(string nombre,int indice,Vector3 tam,Vector3 pos,float angulo)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.GetComponent<Collider>().enabled=false;
            go.transform.SetParent(transform,false);
            go.transform.localPosition=pos;
            go.transform.localRotation=Quaternion.Euler(angulo,0,0);
            go.transform.localScale=tam;
            go.GetComponent<Renderer>().sharedMaterial=capas[indice];
            go.name=nombre;
        }

        public void Apagar()
        {
            cierre=Time.unscaledTime;
            chispas.Stop();
        }

        private void Update()
        {
            float t=Time.unscaledTime-inicio;
            float pulso=.77f+.085f*Mathf.Sin(t*4)+.58f*Mathf.Exp(-5*(t-.6f)*(t-.6f));
            float luz=Mathf.SmoothStep(0,1,t/.36f)*pulso;
            if(cierre>=0) luz*=1-Mathf.SmoothStep(0,1,(Time.unscaledTime-cierre)/.36f);
            foreach(var material in capas) material.SetFloat(Brillo,luz);
        }

        private void OnDestroy()
        {
            foreach(var material in capas) if(material) Destroy(material);
        }
    }
}
