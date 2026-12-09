namespace PlanTaskSystem.Api.Core.Dtos;

/// <summary>
/// 带返回数据的接口返回体。
/// 注意：属性 Success 与静态工厂方法不能同名（同名会触发 CS0102），因此工厂方法统一命名为 Ok / Fail。
/// </summary>
public class ApiResult<T>
{
    public bool Success { get; set; }

    public string Msg { get; set; } = string.Empty;

    public T? Data { get; set; }

    public static ApiResult<T> Ok(T? data, string msg = "ok")
    {
        return new ApiResult<T> { Success = true, Data = data, Msg = msg };
    }

    public static ApiResult<T> Fail(string msg)
    {
        return new ApiResult<T> { Success = false, Msg = msg };
    }
}

/// <summary>
/// 无返回数据的接口返回体
/// </summary>
public class ApiResult
{
    public bool Success { get; set; }

    public string Msg { get; set; } = string.Empty;

    public static ApiResult Ok(string msg = "ok")
    {
        return new ApiResult { Success = true, Msg = msg };
    }

    public static ApiResult Fail(string msg)
    {
        return new ApiResult { Success = false, Msg = msg };
    }
}
