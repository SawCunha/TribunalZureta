using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TribunalZureta
{
    /// <summary>Liga o núcleo à Unity: lê o catálogo de Resources e salva na pasta do usuário.</summary>
    // O Play Mode não recarrega o domínio: sem a limpeza, o perfil do último Play continuaria aberto.
    [AutoStaticsCleanup]
    public static partial class ServicoPerfil
    {
        /// <summary>Perfil em uso, ou null antes de <see cref="Abrir"/>.</summary>
        public static Perfil Atual { get; private set; }

        private static string _pasta;

        /// <summary>Onde ficam os saves. Só os testes trocam; por padrão, a pasta de dados do usuário.</summary>
        public static string Pasta
        {
            get => _pasta ?? Application.persistentDataPath;
            set => _pasta = value;
        }

        /// <param name="slot">De 1 a <see cref="RepositorioPerfil.QuantidadeSlots"/>.</param>
        public static Perfil Abrir(int slot)
        {
            var antes = Atual;
            Atual = Perfil.Abrir(new RepositorioPerfil(Pasta), LerCatalogo(), slot);
            if (antes?.Slot == slot) Atual.HerdarNovas(antes);
            if (Atual.ErroDeCarga != null)
                Debug.LogWarning($"Save do slot {slot}: {Atual.EstadoCarga}. {Atual.ErroDeCarga}");
            return Atual;
        }

        /// <summary>Começa um save em um slot vazio ou danificado e já grava, para ele aparecer na lista.</summary>
        public static bool Criar(int slot, out string erro) => Abrir(slot).Salvar(out erro);

        public static ResumoSlot Resumir(int slot) => new RepositorioPerfil(Pasta).Resumir(slot);

        public static bool Apagar(int slot, out string erro)
        {
            if (!new RepositorioPerfil(Pasta).Apagar(slot, out erro)) return false;
            if (Atual?.Slot == slot) Atual = null; // senão o próximo Salvar traria o save de volta
            return true;
        }

        public static Catalogo LerCatalogo() => Catalogo.Ler(LerTexto("Dados/conteudo"), LerTexto("Dados/conquistas"));

        internal static string LerTexto(string caminho)
        {
            var arquivo = Resources.Load<TextAsset>(caminho);
            if (arquivo == null) throw new InvalidOperationException($"Falta o arquivo Resources/{caminho}.json.");
            return arquivo.text;
        }
    }
}
