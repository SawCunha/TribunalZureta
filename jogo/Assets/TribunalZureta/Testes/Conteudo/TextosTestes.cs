using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TribunalZureta.Testes
{
    public class TextosTestes
    {
        private static TabelaDeTextos Tabela() => TabelaDeTextos.Ler(Resources.Load<TextAsset>("Dados/textos").text);

        [Test]
        public void TodoTexto_ExisteNosTresIdiomas()
        {
            var tabela = Tabela();
            Assert.IsNotEmpty(tabela.Chaves);
            foreach (var chave in tabela.Chaves)
                foreach (var idioma in Textos.Idiomas)
                    Assert.IsTrue(tabela.Tem(chave, idioma), $"{chave} em {idioma}");
        }

        [Test]
        public void TextoComVaga_TemAsMesmasEmTodoIdioma()
        {
            var tabela = Tabela();
            string Vagas(string chave, string idioma) =>
                string.Join(" ", Regex.Matches(tabela.De(chave, idioma), @"\{\d\}").Cast<Match>().Select(m => m.Value).OrderBy(v => v, System.StringComparer.Ordinal));
            foreach (var chave in tabela.Chaves)
                foreach (var idioma in Textos.Idiomas)
                    Assert.AreEqual(Vagas(chave, "pt-BR"), Vagas(chave, idioma), $"{chave} em {idioma}");
        }

        [Test]
        public void TodaChaveUsadaNasTelas_Existe()
        {
            var tabela = Tabela();
            var usadas = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:VisualTreeAsset", new[] { "Assets/TribunalZureta" }))
            {
                var caminho = AssetDatabase.GUIDToAssetPath(guid);
                foreach (Match uso in Regex.Matches(System.IO.File.ReadAllText(caminho), "\"#([^\"]+)\""))
                {
                    usadas++;
                    Assert.IsTrue(tabela.Tem(uso.Groups[1].Value, "pt-BR"), $"{uso.Groups[1].Value} em {caminho}");
                }
            }
            Assert.Greater(usadas, 0);
        }

        [Test]
        public void TodaConquista_TemNomeDescricaoESimbolo()
        {
            var tabela = Tabela();
            foreach (var conquista in ServicoPerfil.LerCatalogo().Conquistas)
            {
                Assert.IsTrue(tabela.Tem($"conquista.{conquista.Id}.nome", "pt-BR"), conquista.Id);
                Assert.IsTrue(tabela.Tem($"conquista.{conquista.Id}.descricao", "pt-BR"), conquista.Id);
                Assert.IsNotNull(Resources.Load<UnityEngine.UIElements.VectorImage>("Conquistas/" + conquista.Id), conquista.Id);
                Assert.IsTrue(tabela.Tem("conquistas.grupo." + conquista.Grupo, "pt-BR"), conquista.Id);
            }
            Assert.IsNotNull(Resources.Load<UnityEngine.UIElements.VectorImage>("Conquistas/secreta"));
        }

        [Test]
        public void SemTraducao_MostraAChave() => Assert.AreEqual("nao.existe", Tabela().De("nao.existe", "en"));

        [Test]
        public void SemTextoDaRegiao_UsaODaLingua() => Assert.AreEqual(Tabela().De("casos.numero", "es"), Tabela().De("casos.numero", "es-ES"));

        [TestCase(SystemLanguage.Portuguese, "pt-BR")]
        [TestCase(SystemLanguage.Spanish, "es")]
        [TestCase(SystemLanguage.Japanese, "en")]
        public void PrimeiroUso_SegueOIdiomaDoSistema(SystemLanguage sistema, string esperado) =>
            Assert.AreEqual(esperado, Opcoes.IdiomaDoSistema(sistema));

        [TestCase(0, 0f)]
        [TestCase(5, 0.25f)]
        [TestCase(10, 1f)]
        public void Volume_EmCurvaQuadratica(int volume, float ganho) => Assert.AreEqual(ganho, Opcoes.Ganho(volume), 0.0001f);
    }
}
