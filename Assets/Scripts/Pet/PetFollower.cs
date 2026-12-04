using UnityEngine;
using TMPro;

namespace RPG.Pet
{
    public class PetFollower : MonoBehaviour
    {
        [Header("Follow Settings")]
        [SerializeField] private float followSpeed = 4f;
        [SerializeField] private float stopDistance = 0.3f;

        [Header("Directional Offsets")]
        [SerializeField] private Vector2 offsetUp = new Vector2(0f, -1.2f);
        [SerializeField] private Vector2 offsetDown = new Vector2(0f, 0.8f);
        [SerializeField] private Vector2 offsetRight = new Vector2(-1.2f, -0.3f);
        [SerializeField] private Vector2 offsetLeft = new Vector2(1.2f, -0.3f);

        [Header("Pet Display Name")]
        [SerializeField] private string petName = "Linh Thú";
        [SerializeField] private Vector3 nameOffset = new Vector3(0f, 0.9f, 0f);
        [SerializeField] private Color nameColor = new Color(1f, 0.92f, 0.4f, 1f); // Golden Yellow
        [SerializeField] private string sortingLayerName = "Entities";
        [SerializeField] private int sortingOrder = 9999;

        private const float HorizontalDirectionDeadzone = 0.05f;

        private Transform playerTransform;
        private Animator playerAnimator;
        private global::PlayerMove playerMove;
        private Animator petAnimator;
        private SpriteRenderer spriteRenderer;
        private Vector2 currentTargetOffset;
        private Vector3 lastPosition;
        private TextMeshPro nameTextComponent;

        // Hash parameters for efficiency
        private static readonly int IsMovingHash = Animator.StringToHash("isMoving");
        private static readonly int IsMovingUpperHash = Animator.StringToHash("IsMoving");
        private static readonly int IsRunHash = Animator.StringToHash("isRun");
        private static readonly int RunUpperHash = Animator.StringToHash("Run");
        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int MoveXHash = Animator.StringToHash("MoveX");
        private static readonly int MoveYHash = Animator.StringToHash("MoveY");
        private static readonly int XHash = Animator.StringToHash("X");
        private static readonly int YHash = Animator.StringToHash("Y");

        private bool hasDirectionalXParam;
        private float lastFacingX = 1f;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            petAnimator = GetComponent<Animator>();
            if (petAnimator == null)
            {
                petAnimator = GetComponentInChildren<Animator>();
            }
            hasDirectionalXParam = HasFloatParameter(XHash);
        }

        private void Start()
        {
            FindPlayer();
            currentTargetOffset = offsetDown;
            lastPosition = transform.position;
            SetupNameDisplay();
        }

        public void Initialize(PetData petData)
        {
            if (petData != null)
            {
                petName = petData.PetName;
                UpdateNameText(petName);
            }
        }

        public void SetPetName(string name)
        {
            petName = name;
            UpdateNameText(petName);
        }

        private void FindPlayer()
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            if (playerObject != null)
            {
                playerTransform = playerObject.transform;
                playerAnimator = playerObject.GetComponent<Animator>();
                playerMove = playerObject.GetComponent<global::PlayerMove>();
            }
        }

        private void LateUpdate()
        {
            if (playerTransform == null)
            {
                FindPlayer();
                if (playerTransform == null) return;
            }

            UpdateTargetOffset();
            MoveTowardsTarget();
            UpdateAnimationsAndFacing();
        }

        private void UpdateTargetOffset()
        {
            if (playerAnimator == null)
            {
                currentTargetOffset = offsetDown;
                return;
            }

            float moveX = playerAnimator.GetFloat("MoveX");
            float moveY = playerAnimator.GetFloat("MoveY");

            if (Mathf.Abs(moveX) >= Mathf.Abs(moveY))
            {
                currentTargetOffset = (moveX > 0f) ? offsetRight : offsetLeft;
            }
            else
            {
                currentTargetOffset = (moveY > 0f) ? offsetUp : offsetDown;
            }
        }

        private void MoveTowardsTarget()
        {
            Vector2 targetPosition = (Vector2)playerTransform.position + currentTargetOffset;
            float distance = Vector2.Distance(transform.position, targetPosition);

            if (distance > stopDistance)
            {
                transform.position = Vector2.Lerp(
                    transform.position,
                    targetPosition,
                    followSpeed * Time.deltaTime
                );
            }
        }

        private void UpdateAnimationsAndFacing()
        {
            // Calculate movement vector this frame
            Vector3 movement = transform.position - lastPosition;
            float currentSpeed = movement.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            bool isMoving = currentSpeed > 0.05f;

            lastPosition = transform.position;

            // Left, diagonal up-left, or diagonal down-left -> Left (-1); all other directions -> Right (+1).
            if (playerMove != null && playerMove.MoveInput.sqrMagnitude > 0.01f)
            {
                lastFacingX = ResolveHorizontalFacing(playerMove.MoveInput);
            }
            else if (isMoving && movement.sqrMagnitude > 0.000001f)
            {
                lastFacingX = ResolveHorizontalFacing(movement);
            }
            else if (playerAnimator != null)
            {
                float playerMoveX = playerAnimator.GetFloat("MoveX");
                if (Mathf.Abs(playerMoveX) > 0.1f)
                {
                    lastFacingX = playerMoveX < 0f ? -1f : 1f;
                }
            }

            if (!hasDirectionalXParam && petAnimator != null && petAnimator.isInitialized)
            {
                hasDirectionalXParam = HasFloatParameter(XHash);
            }

            // Use explicit directional X parameter when Animator supports it;
            // only fall back to flipX for single-direction Animators without an X float parameter.
            if (spriteRenderer != null)
            {
                spriteRenderer.flipX = hasDirectionalXParam ? false : (lastFacingX < 0f);
            }

            // Pass animation parameters to Pet's Animator (set direction before Run state transition)
            if (petAnimator != null)
            {
                SetParameterFloat(XHash, lastFacingX);
                SetParameterFloat(YHash, 0f);

                if (isMoving)
                {
                    SetParameterFloat(MoveXHash, lastFacingX);
                    SetParameterFloat(MoveYHash, 0f);
                }

                SetParameterBool(IsMovingHash, isMoving);
                SetParameterBool(IsMovingUpperHash, isMoving);
                SetParameterBool(IsRunHash, isMoving);
                SetParameterBool(RunUpperHash, isMoving);
                SetParameterFloat(SpeedHash, currentSpeed);
            }
        }

        /// <summary>
        /// Maps 2D movement direction to Left (-1) for left/top-left/bottom-left, otherwise Right (+1).
        /// </summary>
        private static float ResolveHorizontalFacing(Vector2 direction)
        {
            Vector2 normalizedDir = direction.normalized;
            return normalizedDir.x < -HorizontalDirectionDeadzone ? -1f : 1f;
        }

        private bool HasFloatParameter(int paramHash)
        {
            if (petAnimator == null) return false;
            foreach (var param in petAnimator.parameters)
            {
                if (param.nameHash == paramHash && param.type == AnimatorControllerParameterType.Float)
                    return true;
            }
            return false;
        }

        private void SetParameterBool(int paramHash, bool value)
        {
            if (petAnimator == null) return;
            foreach (var param in petAnimator.parameters)
            {
                if (param.nameHash == paramHash && param.type == AnimatorControllerParameterType.Bool)
                {
                    petAnimator.SetBool(paramHash, value);
                    break;
                }
            }
        }

        private void SetParameterFloat(int paramHash, float value)
        {
            if (petAnimator == null) return;
            foreach (var param in petAnimator.parameters)
            {
                if (param.nameHash == paramHash && param.type == AnimatorControllerParameterType.Float)
                {
                    petAnimator.SetFloat(paramHash, value);
                    break;
                }
            }
        }

        private void SetupNameDisplay()
        {
            Transform existingTextObj = transform.Find("PetNameText");
            GameObject textObj;

            if (existingTextObj == null)
            {
                textObj = new GameObject("PetNameText");
                textObj.transform.SetParent(transform, false);
            }
            else
            {
                textObj = existingTextObj.gameObject;
            }

            textObj.transform.localPosition = nameOffset;

            int entitiesLayerId = LayerMask.NameToLayer("Entities");
            if (entitiesLayerId != -1)
            {
                textObj.layer = entitiesLayerId;
            }

            nameTextComponent = textObj.GetComponent<TextMeshPro>();
            if (nameTextComponent == null)
            {
                nameTextComponent = textObj.AddComponent<TextMeshPro>();
            }

            nameTextComponent.alignment = TextAlignmentOptions.Center;
            nameTextComponent.fontSize = 3.2f;
            nameTextComponent.color = nameColor;
            nameTextComponent.fontStyle = FontStyles.Bold;
            
            // Set Sorting Layer to Entities and high Sorting Order
            nameTextComponent.sortingOrder = sortingOrder;

            Renderer textRenderer = nameTextComponent.GetComponent<Renderer>();
            if (textRenderer != null)
            {
                textRenderer.sortingLayerName = sortingLayerName;
                textRenderer.sortingOrder = sortingOrder;
            }

            // Add subtle outline
            nameTextComponent.outlineWidth = 0.2f;
            nameTextComponent.outlineColor = Color.black;

            UpdateNameText(petName);
        }

        private void UpdateNameText(string nameToDisplay)
        {
            if (nameTextComponent != null)
            {
                nameTextComponent.text = nameToDisplay;
            }
        }
    }
}
