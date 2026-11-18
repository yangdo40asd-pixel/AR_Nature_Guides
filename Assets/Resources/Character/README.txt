Character sprite roles (current implementation)

char_idle.png: explorer portrait used by title/profile/chat.
char_success.png: sprout fairy for accepted plant detection.
char_fail.png: flower detective for not-found feedback.

Camera characters use actual plane placement through CharacterARPresenter/ARPlacementController.
Gallery characters are 2D screen-space UI inside the photo context.
Source photos and sprites are shared Resources assets; views must not destroy them.

Current code: Assets/Scripts/Features/AR and Features/Characters.
Historical fixed-screen-space notes were superseded; provenance inventory: docs/references.
