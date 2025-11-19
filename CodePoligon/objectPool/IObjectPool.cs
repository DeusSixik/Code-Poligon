namespace CodePoligon.objectPool;

public interface IObjectPool<T>
{
    T Allocate();
    
    bool Release(T obj);

    void Clear();
}