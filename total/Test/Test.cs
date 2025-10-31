using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

public class Test : MonoBehaviour
{
    public GameObject prefab;
    //public float a;
    public float speed;
    public float force;
    public float hitRadius;
    public Transform shoot;
    //private Rigidbody rb;
    void Start()
    {
        //rb = GetComponent<Rigidbody>();
    }

    // Update is called once per frame
    void Update()
    {
        if (Input.GetMouseButtonDown(1))
        {
            FireLaser();
        }

        // if(Input.GetMouseButtonDown(0))
        // {
        //     GameObject a = Instantiate(prefab,eye.position,Quaternion.identity);
        //     a.GetComponent<Rigidbody>().velocity = transform.forward * speed;
        // }
    }

    private void FireLaser()
    {
        var allHits = Physics.RaycastAll(shoot.transform.position, transform.forward,50f)
            .SelectMany(hit => Physics.OverlapSphere(hit.point, hitRadius))
            .Distinct()
            .ToList();

        foreach (var hit in allHits)
        {
            hit.attachedRigidbody.AddForce(force * transform.forward);
        }
    }


}
