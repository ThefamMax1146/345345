using Photon.Pun;
using Photon.Realtime;
using System;
using System.Collections;
using UnityEngine;
using System.Linq;
using TMPro;

public class TagPlayerManager : MonoBehaviourPunCallbacks, IPunObservable
{
    [Header("Renderers To Change Material")]
    public Renderer[] PlayerParts;

    [Header("Materials")]
    public Material[] TaggedMats;
    private Material[] UnTaggedMats;

    [Header("The Tag Freeze CoolDown")]
    public float FreezeTime = 2;

    [Header("Tagging Cooldown")]
    public float TagCooldownTime = 2.0f;

    [Header("Particles Settings")]
    public bool HasParticles = true;
    public GameObject[] TaggedParticles;

    [Header("Tag Sound Settings")]
    public AudioClip TagSound;
    public AudioSource PlayerAudio;

    [Header("Speed Boost Settings")]
    public bool UseSpeedBoost = true;
    public float BoostedMaxJumpSpeed = 7.3f;
    public float BoostedJumpMultiplier = 1.8f;
    public float BoostedVelocityLimit = 0.45f;

    [Header("Tag Freeze")]
    public bool UseTagFreeze;
    public float TagFreezeTime;

    [Header("Infection Settings")]
    public bool HasInfection = true;
    public int PeopleNeededToActivate = 4;
    public Material[] InfectionMaterials;
    public AudioClip ResetGameSound;
    public float ResetGameDelay;
    [Tooltip("Particles shown when infected in Infection mode")]
    public GameObject[] InfectionParticles;

    [Header("NEW: Enhanced Infection Features")]
    [Tooltip("Time before infection auto-starts when player count reached")]
    public float InfectionStartDelay = 3f;
    [Tooltip("Sound played when infection mode starts")]
    public AudioClip InfectionStartSound;
    [Tooltip("Sound played when last survivor is found")]
    public AudioClip SurvivorWinSound;
    [Tooltip("Visual effect when infection starts")]
    public GameObject InfectionStartEffect;

    [Header("NEW: Game Statistics")]
    [Tooltip("Track game statistics")]
    public bool TrackStats = true;
    public int InfectionGamesWon = 0;
    public int TimesInfected = 0;
    public int TimesSurvived = 0;

    [Header("NEW: UI Elements")]
    [Tooltip("UI Text to show game status")]
    public TextMeshPro GameStatusText;
    [Tooltip("UI Text to show infection countdown")]
    public TextMeshPro CountdownText;

    // Private/State Variables
    [NonSerialized] public bool InTagFreeze;
    [NonSerialized] public bool IsPlaying = true;
    [NonSerialized] public bool Tagged;
    [NonSerialized] public bool IsLastPlayer;
    [HideInInspector] public bool IsInfectionActive = false;

    // NEW: Enhanced state tracking
    [HideInInspector] public bool IsInfectionStarting = false;
    [HideInInspector] public bool WasLastSurvivor = false;
    private float infectionStartTimer = 0f;

    private PhotonView MyView;
    private int TaggedPlayers;
    private int PlayersinRoom;
    private int PlayerCheck;
    private GorillaLocomotion.Player GorillaPlayer;
    private bool IsResetting = false;
    private float taggingCooldownTimer = 0f;

    private float OriginalMaxJumpSpeed;
    private float OriginalJumpMultiplier;
    private float OriginalVelocityLimit;

    private void Start()
    {
        PlayerCheck = PhotonNetwork.CurrentRoom.PlayerCount;
        GorillaPlayer = FindObjectOfType<GorillaLocomotion.Player>();
        MyView = GetComponent<PhotonView>();

        // Save original movement values for speed boost feature
        if (UseSpeedBoost && GorillaPlayer != null)
        {
            SaveOriginalMovementValues();
        }

        // Store original materials for untagged state
        UnTaggedMats = PlayerParts.Length > 0 ? PlayerParts[0].materials : null;

        // Initialize UI
        UpdateGameStatusUI();
    }

    /// <summary>
    /// Saves the original movement parameters for the gorilla player
    /// This allows us to restore them when speed boost is removed
    /// </summary>
    private void SaveOriginalMovementValues()
    {
        OriginalMaxJumpSpeed = GorillaPlayer.maxJumpSpeed;
        OriginalJumpMultiplier = GorillaPlayer.jumpMultiplier;
        OriginalVelocityLimit = GorillaPlayer.velocityLimit;
    }

    private void Update()
    {
        if (IsPlaying)
        {
            UpdateInfectionState();
            HandleParticles();
            UpdatePlayerCount();
            UpdatePlayerMaterials();
            CheckTagStatus();
            HandleInfectionCountdown(); // NEW: Handle infection countdown
            UpdateGameStatusUI(); // NEW: Update UI
        }
        else
        {
            ResetPlayerState();
        }
    }

    /// <summary>
    /// NEW: Handles the countdown timer for infection mode activation
    /// </summary>
    private void HandleInfectionCountdown()
    {
        if (IsInfectionStarting && infectionStartTimer > 0)
        {
            infectionStartTimer -= Time.deltaTime;
            UpdateCountdownUI();

            if (infectionStartTimer <= 0)
            {
                StartInfectionMode();
            }
        }
    }

    /// <summary>
    /// NEW: Updates the countdown UI display
    /// </summary>
    private void UpdateCountdownUI()
    {
        if (CountdownText != null)
        {
            if (IsInfectionStarting)
            {
                CountdownText.text = $"Infection starting in: {Mathf.Ceil(infectionStartTimer)}s";
            }
            else
            {
                CountdownText.text = "";
            }
        }
    }

    /// <summary>
    /// NEW: Updates the game status UI
    /// </summary>
    private void UpdateGameStatusUI()
    {
        if (GameStatusText != null)
        {
            string status = "";
            if (IsInfectionActive)
            {
                int survivorCount = PlayersinRoom - TaggedPlayers;
                status = $"INFECTION MODE - Survivors: {survivorCount} | Infected: {TaggedPlayers}";
            }
            else
            {
                status = $"TAG MODE - Players: {PlayersinRoom}";
            }

            if (TrackStats)
            {
                status += $"\nStats - Games Won: {InfectionGamesWon} | Infected: {TimesInfected} | Survived: {TimesSurvived}";
            }

            GameStatusText.text = status;
        }
    }

    /// <summary>
    /// Checks the current tag status and handles special cases
    /// </summary>
    private void CheckTagStatus()
    {
        // If only one player left and not tagged, tag them
        if (PhotonNetwork.CurrentRoom.PlayerCount == 1 && !Tagged)
        {
            TaggedRPC(false);
        }

        // Check if this player is the last untagged player
        int playerCount = PhotonNetwork.CurrentRoom.PlayerCount - 1;
        bool wasLastPlayer = IsLastPlayer;
        IsLastPlayer = TaggedPlayers == playerCount && !Tagged;

        // NEW: Handle last survivor in infection mode
        if (IsInfectionActive && IsLastPlayer && !wasLastPlayer)
        {
            HandleLastSurvivor();
        }
    }

    /// <summary>
    /// NEW: Handles when a player becomes the last survivor in infection mode
    /// </summary>
    private void HandleLastSurvivor()
    {
        WasLastSurvivor = true;

        // Play survivor win sound
        if (SurvivorWinSound != null && PlayerAudio != null)
        {
            PlayerAudio.clip = SurvivorWinSound;
            PlayerAudio.Play();
        }

        // Update stats
        if (TrackStats)
        {
            TimesSurvived++;
        }

        // Notify all players via RPC
        photonView.RPC("LastSurvivorFoundRPC", RpcTarget.All, photonView.Owner.NickName);
    }

    /// <summary>
    /// Handles particle effects for tagged and infected players
    /// </summary>
    void HandleParticles()
    {
        bool shouldShowTaggedParticles = HasParticles && Tagged && !IsInfectionActive;
        bool shouldShowInfectionParticles = HasParticles && Tagged && IsInfectionActive;

        // Toggle tagged particles
        foreach (GameObject particleObj in TaggedParticles)
        {
            if (particleObj != null)
                particleObj.SetActive(shouldShowTaggedParticles);
        }

        // Toggle infection particles
        foreach (GameObject particleObj in InfectionParticles)
        {
            if (particleObj != null)
                particleObj.SetActive(shouldShowInfectionParticles);
        }
    }

    /// <summary>
    /// Updates the current player count and handles changes
    /// </summary>
    void UpdatePlayerCount()
    {
        PlayersinRoom = PhotonNetwork.CurrentRoom.PlayerCount;
        if (PlayerCheck != PlayersinRoom)
        {
            // Player count changed - update our tracking
            PlayerCheck = PlayersinRoom > PlayerCheck ? PlayerCheck : PlayersinRoom;

            // NEW: Check if we should start infection countdown
            CheckInfectionActivation();
        }
    }

    /// <summary>
    /// NEW: Checks if infection mode should be activated
    /// </summary>
    private void CheckInfectionActivation()
    {
        if (HasInfection && PlayersinRoom >= PeopleNeededToActivate && !IsInfectionActive && !IsInfectionStarting)
        {
            // Start infection countdown
            IsInfectionStarting = true;
            infectionStartTimer = InfectionStartDelay;

            // Notify all players
            photonView.RPC("InfectionCountdownStartRPC", RpcTarget.All, InfectionStartDelay);
        }
        else if (PlayersinRoom < PeopleNeededToActivate && (IsInfectionActive || IsInfectionStarting))
        {
            // Cancel infection if not enough players
            CancelInfectionMode();
        }
    }

    /// <summary>
    /// NEW: Starts infection mode after countdown
    /// </summary>
    private void StartInfectionMode()
    {
        IsInfectionStarting = false;
        IsInfectionActive = true;

        // Play infection start sound
        if (InfectionStartSound != null && PlayerAudio != null)
        {
            PlayerAudio.clip = InfectionStartSound;
            PlayerAudio.Play();
        }

        // Show infection start effect
        if (InfectionStartEffect != null)
        {
            GameObject effect = Instantiate(InfectionStartEffect, transform.position, transform.rotation);
            StartCoroutine(DestroyTagEffectAfterDelay(effect, 3f));
        }

        // Notify all players
        photonView.RPC("InfectionModeStartedRPC", RpcTarget.All);
    }

    /// <summary>
    /// NEW: Cancels infection mode
    /// </summary>
    private void CancelInfectionMode()
    {
        IsInfectionStarting = false;
        IsInfectionActive = false;
        infectionStartTimer = 0f;

        // Notify all players
        photonView.RPC("InfectionModeCancelledRPC", RpcTarget.All);
    }

    /// <summary>
    /// Updates player materials based on their current state
    /// </summary>
    void UpdatePlayerMaterials()
    {
        Material[] materialToUse = IsInfectionActive ?
            (Tagged ? InfectionMaterials : UnTaggedMats) :
            (Tagged ? TaggedMats : UnTaggedMats);

        foreach (Renderer r in PlayerParts)
        {
            r.materials = materialToUse;
        }
    }

    /// <summary>
    /// Updates infection state and counts tagged players
    /// </summary>
    void UpdateInfectionState()
    {
        TaggedPlayers = FindObjectsOfType<TagPlayerManager>().Count(manager => manager.Tagged);
        // Note: IsInfectionActive is now controlled by CheckInfectionActivation()
    }

    /// <summary>
    /// Resets player to untagged state
    /// </summary>
    void ResetPlayerState()
    {
        Tagged = false;
        IsLastPlayer = false;
        WasLastSurvivor = false;

        foreach (Renderer renderer in PlayerParts)
        {
            renderer.materials = UnTaggedMats;
        }

        foreach (GameObject particleObj in InfectionParticles)
        {
            if (particleObj != null)
                particleObj.SetActive(false);
        }
    }

    /// <summary>
    /// Handles when a player leaves the room
    /// </summary>
    public override void OnPlayerLeftRoom(Photon.Realtime.Player otherPlayer)
    {
        PlayersinRoom = PhotonNetwork.CurrentRoom.PlayerCount;
        TaggedPlayers = FindObjectsOfType<TagPlayerManager>().Count(player => player.Tagged);

        if (IsPlaying)
        {
            StartCoroutine(TagMaster());
        }

        // NEW: Enhanced handling for different game modes
        if (IsInfectionActive)
        {
            HandleInfectionOnPlayerLeft();
        }
        else if (TaggedPlayers >= PlayersinRoom && PlayersinRoom > 0)
        {
            // In normal tag mode, if all remaining players are tagged, untag one random player
            UntagRandomPlayer();
        }

        // Check if infection should be cancelled due to low player count
        CheckInfectionActivation();
    }

    /// <summary>
    /// NEW: Enhanced infection handling when players leave
    /// </summary>
    private void HandleInfectionOnPlayerLeft()
    {
        // If only one untagged player remains, they become the last survivor
        int untaggedCount = PlayersinRoom - TaggedPlayers;

        if (untaggedCount == 1)
        {
            // Find the last untagged player and mark them as survivor
            foreach (TagPlayerManager player in FindObjectsOfType<TagPlayerManager>())
            {
                if (!player.Tagged)
                {
                    player.HandleLastSurvivor();
                    break;
                }
            }
        }
        else if (untaggedCount == 0)
        {
            // All players are infected - infection wins, reset game
            photonView.RPC("InfectionWinRPC", RpcTarget.All);
            StartCoroutine(ResetGameAfterDelay(3f));
        }
    }

    /// <summary>
    /// Randomly untags one player (used in normal tag mode)
    /// </summary>
    private void UntagRandomPlayer()
    {
        TagPlayerManager[] allPlayers = FindObjectsOfType<TagPlayerManager>();
        if (allPlayers.Length > 0)
        {
            TagPlayerManager randomPlayer = allPlayers[UnityEngine.Random.Range(0, allPlayers.Length)];
            randomPlayer.photonView.RPC("UnTaggedRPC", RpcTarget.All);
        }
    }

    /// <summary>
    /// NEW: Resets game after a delay
    /// </summary>
    private IEnumerator ResetGameAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        ResetGameRPC();
    }

    /// <summary>
    /// Attempts to tag nearby players
    /// </summary>
    [PunRPC]
    public void TagThisPlayer()
    {
        if (taggingCooldownTimer <= 0)
        {
            bool canTag = CheckPlayerProximity();

            if (canTag)
            {
                if (IsInfectionActive)
                {
                    // In infection mode, tag nearby untagged players
                    TagNearbyPlayers();
                }
                else
                {
                    // In normal tag mode, transfer tag to all players
                    TagAllPlayers();
                }
                StartCoroutine(TaggingCooldown());
            }
        }
    }

    /// <summary>
    /// NEW: Tags nearby untagged players in infection mode
    /// </summary>
    private void TagNearbyPlayers()
    {
        TagPlayerManager[] allPlayers = FindObjectsOfType<TagPlayerManager>();

        foreach (TagPlayerManager player in allPlayers)
        {
            if (!player.Tagged)
            {
                float distance = Vector3.Distance(transform.position, player.transform.position);
                if (distance < 2)
                {
                    player.photonView.RPC("TaggedRPC", RpcTarget.All, true);

                    // Update stats
                    if (TrackStats && player.photonView.IsMine)
                    {
                        player.TimesInfected++;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Checks if there are players within tagging distance
    /// </summary>
    private bool CheckPlayerProximity()
    {
        TagPlayerManager[] allPlayers = FindObjectsOfType<TagPlayerManager>();

        foreach (TagPlayerManager player in allPlayers)
        {
            if (player != this) // Don't check distance to self
            {
                float distance = Vector3.Distance(transform.position, player.transform.position);
                if (distance < 2)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Tags all players and untags the current player (normal tag mode)
    /// </summary>
    private void TagAllPlayers()
    {
        TagPlayerManager[] allPlayers = FindObjectsOfType<TagPlayerManager>();

        foreach (TagPlayerManager player in allPlayers)
        {
            player.photonView.RPC("UnTaggedRPC", RpcTarget.All);
        }

        photonView.RPC("TaggedRPC", RpcTarget.All, true);
    }

    /// <summary>
    /// Handles tagging cooldown
    /// </summary>
    private IEnumerator TaggingCooldown()
    {
        taggingCooldownTimer = TagCooldownTime;

        while (taggingCooldownTimer > 0)
        {
            taggingCooldownTimer -= Time.deltaTime;
            yield return null;
        }

        taggingCooldownTimer = 0;
    }

    /// <summary>
    /// Ensures at least one player is tagged (makes master client it if no one is tagged)
    /// </summary>
    public IEnumerator TagMaster()
    {
        yield return new WaitForSeconds(1);

        if (TaggedPlayers == 0)
        {
            foreach (TagPlayerManager manager in FindObjectsOfType<TagPlayerManager>())
            {
                if (manager.GetComponent<PhotonView>().Owner.IsMasterClient)
                {
                    manager.TaggedRPC(true);
                    break;
                }
            }
        }
    }

    /// <summary>
    /// RPC to tag this player
    /// </summary>
    [PunRPC]
    public void TaggedRPC(bool HasTagFreeze = false)
    {
        if (IsPlaying && !Tagged)
        {
            Tagged = true;
            MyView.RPC("TagSoundRPC", RpcTarget.All);

            if (HasTagFreeze)
            {
                StartCoroutine(TagCooldown());
                StartCoroutine(TagFreeze());
            }

            if (UseSpeedBoost)
            {
                AddSpeedBoost();
            }
        }
    }

    /// <summary>
    /// Destroys a tag effect after a delay
    /// </summary>
    private IEnumerator DestroyTagEffectAfterDelay(GameObject effectObject, float delay)
    {
        yield return new WaitForSeconds(delay);

        if (effectObject != null)
        {
            Destroy(effectObject);
        }
    }

    /// <summary>
    /// RPC to play tag sound
    /// </summary>
    [PunRPC]
    public void TagSoundRPC()
    {
        if (PlayerAudio && TagSound)
        {
            PlayerAudio.clip = TagSound;
            PlayerAudio.Play();
        }
    }

    /// <summary>
    /// RPC to untag this player
    /// </summary>
    [PunRPC]
    public void UnTaggedRPC()
    {
        if (IsPlaying)
        {
            Tagged = false;

            if (UseSpeedBoost)
            {
                RemoveSpeedBoost();
            }
        }
    }

    /// <summary>
    /// Freezes player movement temporarily after being tagged
    /// </summary>
    private IEnumerator TagFreeze()
    {
        if (photonView.IsMine && GorillaPlayer != null)
        {
            GorillaPlayer.disableMovement = true;
            yield return new WaitForSeconds(FreezeTime);
            GorillaPlayer.disableMovement = false;
        }
    }

    /// <summary>
    /// Handles tag freeze cooldown
    /// </summary>
    private IEnumerator TagCooldown()
    {
        InTagFreeze = true;
        yield return new WaitForSeconds(FreezeTime);
        InTagFreeze = false;
    }

    /// <summary>
    /// Adds speed boost to tagged players
    /// </summary>
    public void AddSpeedBoost()
    {
        if (GorillaPlayer != null)
        {
            GorillaPlayer.maxJumpSpeed = BoostedMaxJumpSpeed;
            GorillaPlayer.jumpMultiplier = BoostedJumpMultiplier;
            GorillaPlayer.velocityLimit = BoostedVelocityLimit;
        }
    }

    /// <summary>
    /// Removes speed boost and restores original movement values
    /// </summary>
    public void RemoveSpeedBoost()
    {
        if (GorillaPlayer != null)
        {
            GorillaPlayer.maxJumpSpeed = OriginalMaxJumpSpeed;
            GorillaPlayer.jumpMultiplier = OriginalJumpMultiplier;
            GorillaPlayer.velocityLimit = OriginalVelocityLimit;
        }
    }

    // NEW RPCs for enhanced infection mode

    /// <summary>
    /// NEW: RPC called when infection countdown starts
    /// </summary>
    [PunRPC]
    void InfectionCountdownStartRPC(float countdownTime)
    {
        IsInfectionStarting = true;
        infectionStartTimer = countdownTime;
        Debug.Log($"Infection mode starting in {countdownTime} seconds!");
    }

    /// <summary>
    /// NEW: RPC called when infection mode officially starts
    /// </summary>
    [PunRPC]
    void InfectionModeStartedRPC()
    {
        IsInfectionActive = true;
        IsInfectionStarting = false;
        Debug.Log("INFECTION MODE ACTIVATED!");
    }

    /// <summary>
    /// NEW: RPC called when infection mode is cancelled
    /// </summary>
    [PunRPC]
    void InfectionModeCancelledRPC()
    {
        IsInfectionActive = false;
        IsInfectionStarting = false;
        infectionStartTimer = 0f;
        Debug.Log("Infection mode cancelled - not enough players");
    }

    /// <summary>
    /// NEW: RPC called when last survivor is found
    /// </summary>
    [PunRPC]
    void LastSurvivorFoundRPC(string survivorName)
    {
        Debug.Log($"{survivorName} is the last survivor!");
    }

    /// <summary>
    /// NEW: RPC called when infection wins
    /// </summary>
    [PunRPC]
    void InfectionWinRPC()
    {
        if (TrackStats && Tagged)
        {
            InfectionGamesWon++;
        }
    }

    /// <summary>
    /// RPC to reset the game
    /// </summary>
    [PunRPC]
    void ResetGameRPC()
    {
        if (!IsResetting)
        {
            IsResetting = true;
            StartCoroutine(ResetGameSequence());
        }
    }

    /// <summary>
    /// Sequence for resetting the game
    /// </summary>
    IEnumerator ResetGameSequence()
    {
        yield return new WaitForSeconds(ResetGameDelay);

        if (PlayerAudio && ResetGameSound)
        {
            PlayerAudio.clip = ResetGameSound;
            PlayerAudio.Play();
        }

        IsInfectionActive = false;
        IsInfectionStarting = false;
        infectionStartTimer = 0f;

        UntagAll();

        while (TaggedPlayers != 0) yield return null;

        yield return new WaitForSeconds(1f);
        ChooseRandomToTag();
    }

    /// <summary>
    /// Untags all players
    /// </summary>
    void UntagAll()
    {
        foreach (TagPlayerManager manager in FindObjectsOfType<TagPlayerManager>())
        {
            PhotonView view = manager.photonView;
            view.RPC("UnTaggedRPC", view.Owner);
        }
    }

    /// <summary>
    /// Chooses a random player to tag
    /// </summary>
    void ChooseRandomToTag()
    {
        if (TaggedPlayers == 0)
        {
            TagPlayerManager[] managers = FindObjectsOfType<TagPlayerManager>();
            if (managers.Length > 0)
            {
                int randomIndex = UnityEngine.Random.Range(0, managers.Length);
                TagPlayerManager randomPlayer = managers[randomIndex];

                randomPlayer.Tagged = true;
                randomPlayer.photonView.RPC("TaggedRPC", randomPlayer.photonView.Owner, true);
            }
            IsResetting = false;
        }
    }

    /// <summary>
    /// Tags all players in the room (used for manual infection start)
    /// </summary>
    public void TagAllPlayersInRoom()
    {
        ResetGameRPC();

        if (PhotonNetwork.IsMasterClient)
        {
            foreach (var player in PhotonNetwork.PlayerList)
            {
                photonView.RPC("SetTagged", player);
            }
        }
    }

    /// <summary>
    /// RPC to set a player as tagged
    /// </summary>
    [PunRPC]
    public void SetTagged()
    {
        Tagged = true;

        if (PlayerAudio && TagSound)
        {
            PlayerAudio.clip = TagSound;
            PlayerAudio.Play();
        }

        if (UseSpeedBoost)
        {
            AddSpeedBoost();
        }
    }

    /// <summary>
    /// Photon serialization for network synchronization
    /// </summary>
    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            stream.SendNext(Tagged);
            stream.SendNext(IsLastPlayer);
            stream.SendNext(IsInfectionActive);
            stream.SendNext(WasLastSurvivor);
        }
        else
        {
            Tagged = (bool)stream.ReceiveNext();
            IsLastPlayer = (bool)stream.ReceiveNext();
            IsInfectionActive = (bool)stream.ReceiveNext();
            WasLastSurvivor = (bool)stream.ReceiveNext();
        }
    }
}