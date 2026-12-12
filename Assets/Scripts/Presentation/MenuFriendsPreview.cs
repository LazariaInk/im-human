using System;
using UnityEngine;
using UnityEngine.UI;

namespace ImHuman.Presentation
{
    // Local preview adapter. Steam friend IDs, avatar textures and presence replace this source later.
    public sealed class MenuFriendsPreview : MonoBehaviour
    {
        [Serializable] public sealed class FriendRow
        {
            public string id, nickname, presence;
            public bool online;
            public GameObject root;
            public RawImage avatar;
            public Text state, caption;
            public Button invite;
        }
        public ShipMenuCanvasView menu;
        public InputField search;
        public FriendRow[] rows;
        public Text notice;
        private void Awake()
        {
            foreach (var row in rows)
            {
                var friend = row;
                row.invite.onClick.AddListener(() =>
                {
                    if (menu.PreviewFriendState(friend.nickname) == "Invitat")
                        menu.PreviewAcceptFriend(friend.nickname);
                    else if (menu.PreviewFriendState(friend.nickname) == "În echipaj")
                        menu.PreviewRemoveFriend(friend.nickname);
                    else if (!menu.PreviewInviteFriend(friend.nickname))
                        notice.text = ImHuman.Localization.UiLocale.T("Echipaj plin · maximum 3 jucători.");
                    else notice.text = ImHuman.Localization.UiLocale.T("Invitație simulată. Apasă Acceptă demo pentru a testa.");
                    Refresh();
                });
            }
            search.onValueChanged.AddListener(_ => Refresh()); Refresh();
        }
        private void Start() { ImHuman.Localization.UiLocale.Changed += Refresh; }
        private void OnDestroy() { ImHuman.Localization.UiLocale.Changed -= Refresh; }
        private void OnEnable() { if (menu != null && rows != null) Refresh(); }
        private void Refresh()
        {
            foreach (var row in rows)
            {
                bool show = row.nickname.IndexOf(search.text.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
                row.root.SetActive(show);
                var state = menu.PreviewFriendState(row.nickname);
                row.state.text = ImHuman.Localization.UiLocale.T(state ?? row.presence);
                row.state.color = row.online ? CrewBluePalette.Accent : CrewBluePalette.Muted;
                row.caption.text = state == "Invitat" ? "Acceptă demo" : state == "În echipaj" ? "Scoate" : row.online ? "Invită" : "Offline";
                row.caption.text = ImHuman.Localization.UiLocale.T(row.caption.text);
                row.invite.interactable = row.online;
            }
        }
    }
}


