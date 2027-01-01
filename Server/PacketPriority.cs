using System.Collections.Immutable;
using System.Reflection;
using System.Reflection.Emit;
using Handler = System.Func<Player, byte[], System.Threading.Tasks.Task<bool>>;

namespace BalanceStudio;

// Gateway exposes subscription order for reading, but has no public priority setter.
// Bind only the exact immutable field and use the same compare/exchange as Add and Dispose.
internal static class PacketPriority
{
    enum Result { Missing, First, Moved }
    delegate Result Promote(GameEvent<Handler> packet, string owner, Handler handler);
    static readonly Lazy<Promote> Bound = new(Bind);
    static readonly Lazy<Action<GameEvent<Handler>>> Invalidate = new(() =>
        (typeof(GameEvent<Handler>).GetMethod("InvalidateCache", BindingFlags.Instance | BindingFlags.NonPublic,
            null, Type.EmptyTypes, null) ?? throw new MissingMethodException("GameEvent.InvalidateCache"))
        .CreateDelegate<Action<GameEvent<Handler>>>());

    internal static long Ensure(GameEvent<Handler> packet, string owner, Handler handler, Action<string> log)
    {
        try
        {
            long revision = packet.Revision;
            var invalidate = Invalidate.Value; // Bind before mutating. Invalidate also bumps SourceRevisionClock.
            var result = Bound.Value(packet, owner, handler);
            if (result == Result.First) return revision;
            if (result == Result.Moved)
            {
                invalidate(packet);
                // Leave any concurrent registration visible to EnsurePromotedIfNeeded.
                return revision + 1;
            }
        }
        catch (Exception ex) { log($"[packets] {ex.GetType().Name}"); }
        log($"[packets] Cannot promote {owner}/{handler.Method.Name}. Check Gateway compatibility.");
        return -1;
    }

    static Promote Bind()
    {
        var type = typeof(GameEvent<Handler>);
        var field = type.GetField("_subscribers", BindingFlags.NonPublic | BindingFlags.Instance)
            ?? throw new MissingFieldException();
        if (field.FieldType.GetGenericTypeDefinition() != typeof(ImmutableArray<>)) throw new NotSupportedException();
        var row = field.FieldType.GetGenericArguments()[0];
        var update = typeof(PacketPriority).GetMethod(nameof(Update), BindingFlags.Static | BindingFlags.NonPublic)!
            .MakeGenericMethod(row);
        var method = new DynamicMethod("PromotePacket", typeof(Result), [type, typeof(string), typeof(Handler)], type, true);
        var il = method.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Ldflda, field);
        il.Emit(OpCodes.Ldarg_1);
        il.Emit(OpCodes.Ldarg_2);
        il.Emit(OpCodes.Call, update);
        il.Emit(OpCodes.Ret);
        return method.CreateDelegate<Promote>();
    }

    static Result Update<T>(ref ImmutableArray<T> location, string owner, Handler handler)
    {
        var name = typeof(T).GetProperty("Owner") ?? throw new MissingMemberException();
        var run = typeof(T).GetProperty("Run") ?? throw new MissingMemberException();
        bool found = false;
        bool changed = ImmutableInterlocked.Update(ref location, current =>
        {
            found = false;
            for (int i = 0; i < current.Length; i++)
            {
                if (!Equals(name.GetValue(current[i]), owner) || !Equals(run.GetValue(current[i]), handler)) continue;
                found = true;
                return i == 0 ? current : current.RemoveAt(i).Insert(0, current[i]);
            }
            return current;
        });
        return changed ? Result.Moved : found ? Result.First : Result.Missing;
    }
}
