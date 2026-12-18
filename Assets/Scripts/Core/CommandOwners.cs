using System.Collections.Generic;

namespace BeforeJam.Core
{
    /// <summary>
    /// 이름마다 지금 그 이름을 쥔 주인 하나를 적어 둔다. Yarn 명령처럼 이름 하나에 처리기 하나만 걸리는 표에서,
    /// 누가 걸었는지 알아야 새 주인이 걸 때 앞 것을 풀고, 옛 주인이 늦게 풀 때 새 주인의 것을 풀지 않는다.
    /// Unity를 쓰지 않는 셈이라 EditMode 시험으로 본다.
    /// </summary>
    public sealed class CommandOwners
    {
        readonly Dictionary<string, object> owners = new Dictionary<string, object>();

        /// <summary>이름을 owner의 것으로 적는다. 그 이름을 이미 누가(owner 자신도) 쥐고 있었으면 true: 부른 쪽이 앞 처리기를 먼저 푼다.</summary>
        public bool Claim(string name, object owner)
        {
            bool held = owners.ContainsKey(name);
            owners[name] = owner;
            return held;
        }

        /// <summary>owner가 그 이름을 쥐고 있을 때만 지우고 true: 부른 쪽이 처리기를 푼다. 다른 주인의 것이거나 없으면 false.</summary>
        public bool Release(string name, object owner)
        {
            if (!owners.TryGetValue(name, out object current) || !ReferenceEquals(current, owner)) return false;
            owners.Remove(name);
            return true;
        }

        /// <summary>적힌 이름을 모두 지우고, 지운 이름들을 돌려준다.</summary>
        public List<string> Clear()
        {
            var names = new List<string>(owners.Keys);
            owners.Clear();
            return names;
        }
    }
}
