using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using SweetSpot.Core.Goals;
using SweetSpot.Core.Session;

namespace SweetSpot.Core.Tests.Session
{
    /// <summary>
    /// Genel API yüzeyi sözleşmesi: oturumun güvencelerini (E_max, deneme başına bir teklif) delen üyeler dışarıya açık olmamalı.
    /// Yansıma ile sınanır; test derlemesi InternalsVisibleTo ile internal üyeleri çağırabilse de genel yüzeyde görünmezler.
    /// </summary>
    public sealed class ApiSurfaceTests
    {
        private const BindingFlags PublicInstance = BindingFlags.Public | BindingFlags.Instance;
        private const BindingFlags NonPublicInstance = BindingFlags.NonPublic | BindingFlags.Instance;

        [Test]
        public void GrantMoves_IsInternal_SoGameCodeCannotSkipTheOfferFlow()
        {
            Assert.IsNull(typeof(GameSession).GetMethod("GrantMoves", PublicInstance), "GrantMoves genel API'de olmamalı");
            Assert.IsNotNull(typeof(GameSession).GetMethod("GrantMoves", NonPublicInstance), "GrantMoves silinmemeli, internal kalmalı (Sim kullanır)");
        }

        [Test]
        public void SimulationAndTestHelpers_StayPublic()
        {
            foreach (string name in new[] { "Clone", "CloneWithRefill", "GetValidMoves" })
                Assert.IsNotNull(typeof(GameSession).GetMethod(name, PublicInstance), name + " genel kalmalı");
        }

        [Test]
        public void SessionGoals_AreExposedAsAReadOnlyInterface()
        {
            PropertyInfo goals = typeof(GameSession).GetProperty("Goals", PublicInstance);
            Assert.AreEqual(typeof(IGoalProgress), goals.PropertyType, "Goals değişebilir GoalTracker'ı değil, salt okunur arayüzü vermeli");
        }

        [Test]
        public void IGoalProgress_HasOnlyTheReadMembers()
        {
            string[] members = typeof(IGoalProgress).GetMembers().Select(m => m.Name).OrderBy(n => n, StringComparer.Ordinal).ToArray();
            CollectionAssert.AreEqual(new[] { "GetGoal", "GoalCount", "IsComplete", "ProgressSnapshot", "RemainingUnits", "TotalUnits", "get_GoalCount", "get_IsComplete", "get_RemainingUnits", "get_TotalUnits" }, members);
        }

        [Test]
        public void GoalTracker_MutatorsAreNotPublic_AndTheReadMembersStayPublic()
        {
            Assert.IsNull(typeof(GoalTracker).GetMethod("OnPieceDestroyed", PublicInstance), "OnPieceDestroyed yalnız oturuma açık olmalı");
            Assert.IsNull(typeof(GoalTracker).GetProperties(PublicInstance).FirstOrDefault(p => p.GetIndexParameters().Length > 0), "dizinleyici değişebilir hedefi sızdırır");
            foreach (string name in new[] { "TotalUnits", "RemainingUnits", "IsComplete" })
                Assert.IsNotNull(typeof(GoalTracker).GetProperty(name, PublicInstance), name + " genel kalmalı");
        }

        [Test]
        public void GoalInfo_IsAnImmutableSnapshot()
        {
            Assert.IsTrue(typeof(GoalInfo).IsValueType);
            foreach (PropertyInfo p in typeof(GoalInfo).GetProperties(PublicInstance))
                Assert.IsFalse(p.CanWrite, p.Name + " yazılabilir olmamalı");
            foreach (FieldInfo f in typeof(GoalInfo).GetFields(PublicInstance))
                Assert.IsTrue(f.IsInitOnly, f.Name + " salt okunur olmalı");
            Assert.IsEmpty(typeof(GoalInfo).GetMethods(PublicInstance | BindingFlags.DeclaredOnly).Where(m => !m.IsSpecialName), "değiştiren yöntem olmamalı");
        }

        [Test]
        public void TheSessionGoalsView_ExposesNoWayBackToTheTracker()
        {
            Type view = typeof(GameSession).Assembly.GetType("SweetSpot.Core.Goals.GoalProgressView");
            Assert.IsNotNull(view);
            Assert.IsFalse(view.IsPublic, "görünüm sınıfı internal");
            Assert.IsFalse(typeof(GoalTracker).GetInterfaces().Contains(typeof(IGoalProgress)), "izleyici arayüzü doğrudan uygulamaz");
            foreach (MethodInfo m in view.GetMethods(PublicInstance | BindingFlags.DeclaredOnly))
                Assert.AreNotEqual(typeof(GoalTracker), m.ReturnType, m.Name + " izleyiciyi sızdırmamalı");
            foreach (PropertyInfo p in view.GetProperties(PublicInstance | BindingFlags.DeclaredOnly))
                Assert.AreNotEqual(typeof(GoalTracker), p.PropertyType, p.Name + " izleyiciyi sızdırmamalı");
        }
    }
}
