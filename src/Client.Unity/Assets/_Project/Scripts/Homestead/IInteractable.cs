using UnityEngine;

namespace AF.Client.Homestead
{
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        void Interact(GameObject interactor);
    }
}
