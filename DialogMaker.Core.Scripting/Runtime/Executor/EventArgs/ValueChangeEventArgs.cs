namespace DialogMaker.Core.Scripting.Runtime.Executor
{
    /// <summary>
    /// Argument of value change event
    /// </summary>
    /// <typeparam name="T">Type of changed value</typeparam>
    /// <param name="OldValue">Value that was replaced by new value</param>
    /// <param name="NewValue">New value</param>
    public record struct ValueChangeEventArgs<T>(T? OldValue, T? NewValue);
}
