using System.Collections;
using UnityEngine;

namespace BlockBlast
{
                 
                                                                     
                                                                                          
                                                                               
        
                                                                                 
                                                                                          
                  
    public class RocketBooster : MonoBehaviour
    {
        [SerializeField] private float launchSpeed = 18f;
        [SerializeField] private TrailRenderer trailRenderer;

                                                                          
                                                            
                                                                          

                     
                                                                   
                                                          
                      
        public void TriggerBoosterOnColumn(int targetColumn)
        {
            StartCoroutine(BoosterSequence(targetColumn));
        }

        private IEnumerator BoosterSequence(int col)
        {
                                 
            if (GridManager.Instance == null) yield break;

            Vector3 startPos = GridManager.Instance.GetWorldPos(col, -2);                         
            Vector3 endPos   = GridManager.Instance.GetWorldPos(col, GridManager.Instance.height + 2);

            transform.position = startPos;
            gameObject.SetActive(true);

                                   
            float elapsed  = 0f;
            float duration = Vector3.Distance(startPos, endPos) / Mathf.Max(0.01f, launchSpeed);

            while (elapsed < duration)
            {
                transform.position = Vector3.Lerp(startPos, endPos, elapsed / duration);
                elapsed += Time.deltaTime;
                yield return null;
            }

                                
            GridManager.Instance.ClearColumn(col);
            Destroy(gameObject);
        }
    }
}
