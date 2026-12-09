using ImageFactory.Components;
using ImageFactory.Managers;
using UnityEngine;
using Zenject;

namespace ImageFactory.Installers
{
    internal class IFCoreInstaller : Installer
    {
        public override void InstallBindings()
        {
            // Binding all the interfaces but not the actual type so we don't couple that specific implementation.
            // This allows much more room to change stuff in the future (for example, if we wanted to have a different
            //   sprite loader, all we would have to do is make a new class, follow the implemntation, and change the
            //   type here.)
            // Binding all interfaces also allows us to use the Zenject kernal management interfaces like IInitializable,
            //   IDisposable, and ITickable.

            Container.BindInterfacesAndSelfTo<ImageManager>().AsSingle();
            Container.BindInterfacesTo<CachedIFSpriteLoader>().AsSingle();
            Container.BindInterfacesTo<SimpleAnimationStateUpdater>().AsSingle();
            Container.BindInterfacesAndSelfTo<ResourceLoader>().AsSingle();
            Container.BindInterfacesAndSelfTo<MetadataStore>().AsSingle();
            Container.Bind<DynamicCacheMediaLoader>().AsSingle();
            Container.Bind<PresentationStore>().AsSingle();
            // BindMemoryPool registers a non-singleton IDisposable contract, which collides with the game's own
            // AsSingle IDisposable binding (PlatformInstaller, 1.47+). Bind the pool manually instead.
            Container.Bind<IFactory<IFSprite>>().To<SpriteFactory>().AsSingle().WithArguments(ImageTemplate());
            Container.Bind<IFSprite.Pool>().AsSingle().WithArguments(new MemoryPoolSettings(5, int.MaxValue, PoolExpandMethods.OneAtATime, false));
        }

        private class SpriteFactory : IFactory<IFSprite>
        {
            private readonly DiContainer _container;
            private readonly IFSprite _template;

            public SpriteFactory(DiContainer container, IFSprite template)
            {
                _container = container;
                _template = template;
            }

            public IFSprite Create() => _container.InstantiatePrefabForComponent<IFSprite>(_template.gameObject);
        }

        private IFSprite ImageTemplate()
        {
            GameObject root = new GameObject("IF Image");
            IFSprite ifc = root.AddComponent<IFSprite>();
            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();

            ifc.Setup(renderer);
            Object.DontDestroyOnLoad(root);
            root.gameObject.SetActive(false);
            return ifc;
        }
    }
}
