using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;

namespace TribunalZureta.Testes
{
    public class RedatorTestes
    {
        private const string Exemplos = "Formato: manchete | frase\nElevador pede demissão e desce sozinho | Colegas já esperavam.";

        private sealed class Llm : ILinguagem
        {
            public string[] Pedacos;
            public Exception Erro;
            public string Pedido;

            public Task GerarAsync(IReadOnlyList<Mensagem> mensagens, OpcoesDeGeracao opcoes, Func<string, bool> aoReceber, CancellationToken cancelar)
            {
                Pedido = mensagens[1].Texto;
                foreach (var pedaco in Pedacos) aoReceber(pedaco);
                return Erro == null ? Task.CompletedTask : Task.FromException(Erro);
            }
        }

        private static readonly TextosDoCaso Caso = new TextosDoCaso { Crime = "ensinar um pombo", Narracao = new List<string> { "Um pombo pousou." }, Segredo = "o segredo" };

        private static List<Manchete> Escrever(Llm llm)
        {
            var saiu = new List<Manchete>();
            var quantas = Redator.EscreverAsync(llm, new TextosDaIA.DoJornal { Instrucoes = Exemplos, Pedido = "{crime}: {narracao}" }, Caso, false, saiu.Add, CancellationToken.None).GetAwaiter().GetResult();
            Assert.AreEqual(quantas, saiu.Count);
            return saiu;
        }

        [Test]
        public void Noticias_SaemUmaAUma_SemOSegredo()
        {
            var llm = new Llm { Pedacos = new[] { "Pombo cobra ", "o banco | Estátua ", "deve cem anos.\nMilho sobe de preço | Fila na praça.", "\n" } };
            var saiu = Escrever(llm);
            Assert.AreEqual(2, saiu.Count);
            Assert.AreEqual("Pombo cobra o banco", saiu[0].Titulo);
            Assert.AreEqual("Estátua deve cem anos.", saiu[0].Linha);
            Assert.AreEqual("ensinar um pombo: Um pombo pousou.", llm.Pedido);
        }

        [Test]
        public void Noticia_ComPalavrao_SemFormatoOuCopiada_NaoSai()
        {
            foreach (var linha in new[] { "Pombo faz merda na praça | Estátua reclama.", "Pombo sem segunda parte", "Pombo cobra o banco | Estátua prometeu pagar e não cump", "Elevador pede demissão e desce sozinho | Outra frase nova." })
                Assert.IsNull(Redator.Ler(linha, Exemplos, false), linha);
        }

        [Test]
        public void SemALlm_NaoDaErro() =>
            Assert.AreEqual(1, Escrever(new Llm { Pedacos = new[] { "Pombo cobra o banco | Estátua deve.\nPela meta" }, Erro = new FalhaDeMotorException("caiu") }).Count);

        [Test]
        public void TodoCaso_TemQuatroNoticiasProntas()
        {
            foreach (var idioma in Textos.Idiomas)
            foreach (var caso in ServicoPerfil.LerCatalogo().Casos)
            {
                var textos = TextosDoCaso.Ler(Resources.Load<TextAsset>(TextosDoCaso.Caminho(caso.Id, idioma)).text, RegrasDoTribunal.Ler(Resources.Load<TextAsset>("Dados/regras-do-tribunal").text));
                Assert.AreEqual(4, textos.Jornal?.Count, caso.Id + " " + idioma);
                foreach (var m in textos.Jornal) Assert.IsNotNull(Redator.Ler(m.Titulo + "|" + m.Linha, "", false), m.Titulo);
            }
        }
    }
}
