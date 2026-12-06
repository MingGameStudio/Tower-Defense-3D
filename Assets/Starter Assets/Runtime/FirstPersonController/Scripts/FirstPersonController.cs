using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StarterAssets
{
	[RequireComponent(typeof(CharacterController))]
#if ENABLE_INPUT_SYSTEM
	[RequireComponent(typeof(PlayerInput))]
#endif
	public class FirstPersonController : MonoBehaviour
	{
		[Header("Player")]
		[Tooltip("Move speed of the character in m/s")]
		public float MoveSpeed = 4.0f;
		[Tooltip("Sprint speed of the character in m/s")]
		public float SprintSpeed = 6.0f;
		[Tooltip("Rotation speed of the character")]
		public float RotationSpeed = 1.0f;
		[Tooltip("Acceleration and deceleration")]
		public float SpeedChangeRate = 10.0f;

		[Space(10)]
		[Tooltip("The height the player can jump")]
		public float JumpHeight = 1.2f;
		[Tooltip("The character uses its own gravity value. The engine default is -9.81f")]
		public float Gravity = -15.0f;

		[Space(10)]
		[Tooltip("Time required to pass before being able to jump again. Set to 0f to instantly jump again")]
		public float JumpTimeout = 0.1f;
		[Tooltip("Time required to pass before entering the fall state. Useful for walking down stairs")]
		public float FallTimeout = 0.15f;

		[Header("Player Grounded")]
		[Tooltip("If the character is grounded or not. Not part of the CharacterController built in grounded check")]
		public bool Grounded = true;
		[Tooltip("Useful for rough ground")]
		public float GroundedOffset = -0.14f;
		[Tooltip("The radius of the grounded check. Should match the radius of the CharacterController")]
		public float GroundedRadius = 0.5f;
		[Tooltip("What layers the character uses as ground")]
		public LayerMask GroundLayers;

		[Header("Cinemachine")]
		[Tooltip("The follow target set in the Cinemachine Virtual Camera that the camera will follow")]
		public GameObject CinemachineCameraTarget;
		[Tooltip("How far in degrees can you move the camera up")]
		public float TopClamp = 90.0f;
		[Tooltip("How far in degrees can you move the camera down")]
		public float BottomClamp = -90.0f;

		[Header("Shooting")]
		[Tooltip("Sound to play when left mouse button is clicked")]
		public AudioClip ShootingSound;
		[Tooltip("Volume used for the shooting sound")]
		[Range(0f, 1f)]
		public float ShootingVolume = 1.0f;
		[Tooltip("Particle prefab to spawn when shooting")]
		public GameObject ShootingVfxPrefab;
		[Tooltip("Position/rotation where the shooting VFX should spawn")]
		public Transform ShootingVfxSpawnPoint;
		[Tooltip("Particle prefab to spawn when a shot hits a target")]
		public GameObject ImpactVfxPrefab;
		[Tooltip("Camera FOV while aiming")]
		public float AimFov = 40f;
		[Tooltip("How fast the camera transitions between normal and aim FOV")]
		public float AimFovSpeed = 12f;

		// cinemachine
		private float _cinemachineTargetPitch;

		// player
		private float _speed;
		private float _rotationVelocity;
		private float _verticalVelocity;
		private float _terminalVelocity = 53.0f;

		// timeout deltatime
		private float _jumpTimeoutDelta;
		private float _fallTimeoutDelta;

	
#if ENABLE_INPUT_SYSTEM
		private PlayerInput _playerInput;
#endif
		private CharacterController _controller;
		private StarterAssetsInputs _input;
		private GameObject _mainCamera;
		private Component _cinemachineCamera;
		private GunRecoil _gunRecoil;
		private GameState _gameState;
		private float _defaultFov;

		private const float _threshold = 0.01f;
		private const float _reloadDuration = 2f;

		private bool IsCurrentDeviceMouse
		{
			get
			{
				#if ENABLE_INPUT_SYSTEM
				return _playerInput.currentControlScheme == "KeyboardMouse";
				#else
				return false;
				#endif
			}
		}

		private void Awake()
		{
			// get a reference to our main camera
			if (_mainCamera == null)
			{
				_mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
			}
		}

		private void Start()
		{
			_controller = GetComponent<CharacterController>();
			_input = GetComponent<StarterAssetsInputs>();
			_gameState = FindFirstObjectByType<GameState>();
			if (_mainCamera != null)
			{
				_gunRecoil = _mainCamera.GetComponentInChildren<GunRecoil>();
			}

			_cinemachineCamera = FindCinemachineCamera();
			if (_cinemachineCamera != null && TryGetCinemachineFov(_cinemachineCamera, out float fov))
			{
				_defaultFov = fov;
			}
#if ENABLE_INPUT_SYSTEM
			_playerInput = GetComponent<PlayerInput>();
#else
			Debug.LogError( "Starter Assets package is missing dependencies. Please use Tools/Starter Assets/Reinstall Dependencies to fix it");
#endif

			// reset our timeouts on start
			_jumpTimeoutDelta = JumpTimeout;
			_fallTimeoutDelta = FallTimeout;
		}

		private void Update()
		{
			JumpAndGravity();
			GroundedCheck();
			Move();
			HandleAim();
			HandleReload();
			HandleShoot();
		}

		private void LateUpdate()
		{
			CameraRotation();
		}

		private void GroundedCheck()
		{
			// set sphere position, with offset
			Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z);
			Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers, QueryTriggerInteraction.Ignore);
		}

		private void CameraRotation()
		{
			// if there is an input
			if (_input.look.sqrMagnitude >= _threshold)
			{
				//Don't multiply mouse input by Time.deltaTime
				float deltaTimeMultiplier = IsCurrentDeviceMouse ? 1.0f : Time.deltaTime;
				
				_cinemachineTargetPitch += _input.look.y * RotationSpeed * deltaTimeMultiplier;
				_rotationVelocity = _input.look.x * RotationSpeed * deltaTimeMultiplier;

				// clamp our pitch rotation
				_cinemachineTargetPitch = ClampAngle(_cinemachineTargetPitch, BottomClamp, TopClamp);

				// Update Cinemachine camera target pitch
				CinemachineCameraTarget.transform.localRotation = Quaternion.Euler(_cinemachineTargetPitch, 0.0f, 0.0f);

				// rotate the player left and right
				transform.Rotate(Vector3.up * _rotationVelocity);
			}
		}

		private void Move()
		{
			// set target speed based on move speed, sprint speed and if sprint is pressed
			float targetSpeed = _input.sprint ? SprintSpeed : MoveSpeed;

			// a simplistic acceleration and deceleration designed to be easy to remove, replace, or iterate upon

			// note: Vector2's == operator uses approximation so is not floating point error prone, and is cheaper than magnitude
			// if there is no input, set the target speed to 0
			if (_input.move == Vector2.zero) targetSpeed = 0.0f;

			// a reference to the players current horizontal velocity
			float currentHorizontalSpeed = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z).magnitude;

			float speedOffset = 0.1f;
			float inputMagnitude = _input.analogMovement ? _input.move.magnitude : 1f;

			// accelerate or decelerate to target speed
			if (currentHorizontalSpeed < targetSpeed - speedOffset || currentHorizontalSpeed > targetSpeed + speedOffset)
			{
				// creates curved result rather than a linear one giving a more organic speed change
				// note T in Lerp is clamped, so we don't need to clamp our speed
				_speed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed * inputMagnitude, Time.deltaTime * SpeedChangeRate);

				// round speed to 3 decimal places
				_speed = Mathf.Round(_speed * 1000f) / 1000f;
			}
			else
			{
				_speed = targetSpeed;
			}

			// normalise input direction
			Vector3 inputDirection = new Vector3(_input.move.x, 0.0f, _input.move.y).normalized;

			// note: Vector2's != operator uses approximation so is not floating point error prone, and is cheaper than magnitude
			// if there is a move input rotate player when the player is moving
			if (_input.move != Vector2.zero)
			{
				// move
				inputDirection = transform.right * _input.move.x + transform.forward * _input.move.y;
			}

			// move the player
			_controller.Move(inputDirection.normalized * (_speed * Time.deltaTime) + new Vector3(0.0f, _verticalVelocity, 0.0f) * Time.deltaTime);
		}

		private void JumpAndGravity()
		{
			if (Grounded)
			{
				// reset the fall timeout timer
				_fallTimeoutDelta = FallTimeout;

				// stop our velocity dropping infinitely when grounded
				if (_verticalVelocity < 0.0f)
				{
					_verticalVelocity = -2f;
				}

				// Jump
				if (_input.jump && _jumpTimeoutDelta <= 0.0f)
				{
					// the square root of H * -2 * G = how much velocity needed to reach desired height
					_verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * Gravity);
				}

				// jump timeout
				if (_jumpTimeoutDelta >= 0.0f)
				{
					_jumpTimeoutDelta -= Time.deltaTime;
				}
			}
			else
			{
				// reset the jump timeout timer
				_jumpTimeoutDelta = JumpTimeout;

				// fall timeout
				if (_fallTimeoutDelta >= 0.0f)
				{
					_fallTimeoutDelta -= Time.deltaTime;
				}

				// if we are not grounded, do not jump
				_input.jump = false;
			}

			// apply gravity over time if under terminal (multiply by delta time twice to linearly speed up over time)
			if (_verticalVelocity < _terminalVelocity)
			{
				_verticalVelocity += Gravity * Time.deltaTime;
			}
		}

		private static float ClampAngle(float lfAngle, float lfMin, float lfMax)
		{
			if (lfAngle < -360f) lfAngle += 360f;
			if (lfAngle > 360f) lfAngle -= 360f;
			return Mathf.Clamp(lfAngle, lfMin, lfMax);
		}

		private void HandleShoot()
		{
			if (_gameState != null)
			{
				if (_gameState.reloadTimer > 0f || _gameState.bulletNumber <= 0)
				{
					return;
				}
			}

			bool shootPressedThisFrame;
#if ENABLE_INPUT_SYSTEM
			shootPressedThisFrame = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
			shootPressedThisFrame = Input.GetMouseButtonDown(0);
#endif

			if (!shootPressedThisFrame)
			{
				return;
			}

			if (_gameState != null)
			{
				_gameState.bulletNumber -= 1;
			}

			TryDestroyTargetFromCameraCenter();
			PlayShootVfx();
			if (_gunRecoil != null)
			{
				_gunRecoil.Recoil();
			}

			if (ShootingSound != null)
			{
				AudioSource.PlayClipAtPoint(ShootingSound, transform.position, ShootingVolume);
			}
		}

		private void HandleReload()
		{
			if (_gameState == null)
			{
				return;
			}

			bool reloadPressedThisFrame;
#if ENABLE_INPUT_SYSTEM
			reloadPressedThisFrame = Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
			reloadPressedThisFrame = Input.GetKeyDown(KeyCode.R);
#endif

			if (!reloadPressedThisFrame)
			{
				return;
			}

			if (_gameState.reloadTimer > 0f)
			{
				return;
			}

			_gameState.reloadTimer = _reloadDuration;
		}

		private void HandleAim()
		{
			if (_gameState == null || _cinemachineCamera == null)
			{
				return;
			}

			bool aimingPressed;
#if ENABLE_INPUT_SYSTEM
			aimingPressed = Mouse.current != null && Mouse.current.rightButton.isPressed;
#else
			aimingPressed = Input.GetMouseButton(1);
#endif

			_gameState.isAiming = aimingPressed;

			float targetFov = _gameState.isAiming ? AimFov : _defaultFov;
			if (TryGetCinemachineFov(_cinemachineCamera, out float currentFov))
			{
				float nextFov = Mathf.Lerp(currentFov, targetFov, Time.deltaTime * AimFovSpeed);
				SetCinemachineFov(_cinemachineCamera, nextFov);
			}
		}

		private static Component FindCinemachineCamera()
		{
			MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
			for (int i = 0; i < behaviours.Length; i++)
			{
				MonoBehaviour behaviour = behaviours[i];
				if (behaviour != null && behaviour.GetType().Name == "CinemachineCamera")
				{
					return behaviour;
				}
			}

			return null;
		}

		private static bool TryGetCinemachineFov(Component cinemachineCamera, out float fov)
		{
			fov = 0f;
			if (cinemachineCamera == null)
			{
				return false;
			}

			var lensProperty = cinemachineCamera.GetType().GetProperty("Lens");
			if (lensProperty == null)
			{
				return false;
			}

			object lens = lensProperty.GetValue(cinemachineCamera);
			if (lens == null)
			{
				return false;
			}

			var fovField = lens.GetType().GetField("FieldOfView");
			if (fovField != null)
			{
				fov = (float)fovField.GetValue(lens);
				return true;
			}

			var fovProperty = lens.GetType().GetProperty("FieldOfView");
			if (fovProperty != null)
			{
				fov = (float)fovProperty.GetValue(lens);
				return true;
			}

			return false;
		}

		private static bool SetCinemachineFov(Component cinemachineCamera, float fov)
		{
			if (cinemachineCamera == null)
			{
				return false;
			}

			var lensProperty = cinemachineCamera.GetType().GetProperty("Lens");
			if (lensProperty == null)
			{
				return false;
			}

			object lens = lensProperty.GetValue(cinemachineCamera);
			if (lens == null)
			{
				return false;
			}

			var fovField = lens.GetType().GetField("FieldOfView");
			if (fovField != null)
			{
				fovField.SetValue(lens, fov);
				lensProperty.SetValue(cinemachineCamera, lens);
				return true;
			}

			var fovProperty = lens.GetType().GetProperty("FieldOfView");
			if (fovProperty != null)
			{
				fovProperty.SetValue(lens, fov);
				lensProperty.SetValue(cinemachineCamera, lens);
				return true;
			}

			return false;
		}

		private void PlayShootVfx()
		{
			if (ShootingVfxPrefab == null)
			{
				return;
			}

			Vector3 spawnPosition = ShootingVfxSpawnPoint != null ? ShootingVfxSpawnPoint.position : transform.position;
			Quaternion spawnRotation = ShootingVfxSpawnPoint != null ? ShootingVfxSpawnPoint.rotation : transform.rotation;
			Instantiate(ShootingVfxPrefab, spawnPosition, spawnRotation);
		}

		private void TryDestroyTargetFromCameraCenter()
		{
			if (_mainCamera == null)
			{
				return;
			}

			Camera cameraComponent = _mainCamera.GetComponent<Camera>();
			if (cameraComponent == null)
			{
				return;
			}

			Ray ray = cameraComponent.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
			if (Physics.Raycast(ray, out RaycastHit hitInfo) && hitInfo.collider.CompareTag("Target"))
			{
				if (ImpactVfxPrefab != null)
				{
					Instantiate(ImpactVfxPrefab, hitInfo.point, Quaternion.LookRotation(hitInfo.normal));
				}

				Destroy(hitInfo.collider.gameObject);
			}
		}

		private void OnDrawGizmosSelected()
		{
			Color transparentGreen = new Color(0.0f, 1.0f, 0.0f, 0.35f);
			Color transparentRed = new Color(1.0f, 0.0f, 0.0f, 0.35f);

			if (Grounded) Gizmos.color = transparentGreen;
			else Gizmos.color = transparentRed;

			// when selected, draw a gizmo in the position of, and matching radius of, the grounded collider
			Gizmos.DrawSphere(new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z), GroundedRadius);
		}
	}

}
