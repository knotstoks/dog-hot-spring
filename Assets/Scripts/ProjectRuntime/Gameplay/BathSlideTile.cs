using System.Collections.Generic;
using BroccoliBunnyStudios.Sound;
using BroccoliBunnyStudios.Utils;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using ProjectRuntime.Data;
using ProjectRuntime.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ProjectRuntime.Gameplay
{
    public enum TileColor
    {
        NONE = 0,
        RED = 1,
        BLUE = 2,
        GREEN = 3,
        YELLOW = 4,
        ORANGE = 5,
        WHITE = 6,
        BLACK = 7,
        PURPLE = 8,
        PINK = 9,
    }

    public enum AxisAlignEnum
    {
        NONE = 0,
        BOTH = 1,
        HORIZONTAL = 2,
        VERTICAL = 3,
    }

    public class BathSlideTile : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
    {
        [field: SerializeField, Header("Scene References")]
        private Animator TileAnimator { get; set; }

        [field: SerializeField]
        public Transform BottomLeftTransform { get; private set; }

        [field: SerializeField]
        private TextMeshProUGUI DropsLeftTMP { get; set; }

        [field: SerializeField]
        private List<Transform> DropTransforms { get; set; }

        [field: SerializeField]
        private SpriteRenderer SpriteRenderer { get; set; }

        [field: SerializeField]
        private SpriteRenderer OverlaidSpriteRenderer { get; set; }

        [field: SerializeField, Header("Ice Block Logic")]
        private TextMeshProUGUI IceCracksLeftTMP { get; set; }

        [field: SerializeField, Header("Axis Align Logic")]
        private SpriteRenderer HoritzontalAxisAlignSpriteRenderer { get; set; }

        [field: SerializeField]
        private SpriteRenderer VerticalAxisAlignSpriteRenderer { get; set; }

        [field: SerializeField, Header("Sfxes")]
        private AudioPlaybackInfo DragSfx { get; set; }

        [field: SerializeField]
        private AudioPlaybackInfo ReleaseSfx { get; set; }

        [field: SerializeField]
        private AudioPlaybackInfo IceShatterSfx { get; set; }

        [field: SerializeField]
        private AudioPlaybackInfo FogDissolveSfx { get; set; }

        public TileShape TileShape { get; private set; }
        public TileColor TileColor { get; private set; }
        public bool CanDropIn => this._dropsLeft > 0 && this._iceCracksLeft == 0 && this._fogDropsLeft == 0;

        // Currently dragged tile, can be null
        public static BathSlideTile CurrentDraggedTile { get; private set; } = null;

        // Internal variables for drag handling
        private const int InvalidPointerId = -99;
        private static int s_currentPointerId = InvalidPointerId;
        private Vector3 _dragOffset;
        private ContactFilter2D _contactFilter;
        private bool _hasStartedDragging = false;
        private PointerEventData _currentEventData = null;
        private readonly float _slowDownAmount = 0.1f;
        private readonly float _dragSpeed = 0.2f;
        private Vector2Int? _lastDragCell;
        private readonly List<RaycastHit2D> _hits = new();
        private BathSlideTile _partner;
        private Vector2Int _partnerOffset;
        private GameObject _chain;

        private List<BoxCollider2D> _myColliders;
        private int _dropsLeft;

        private bool CanMove => this._isEmptyTile || (this._iceCracksLeft == 0 && this._dropsLeft > 0);

        // Ice Logic
        private int _iceCracksLeft;

        // Empty Tile Logic
        private bool _isEmptyTile;

        // Axis Align Logic
        private AxisAlignEnum _axisAlignEnum;

        // Fog Logic
        private int _fogDropsLeft;

        // Juice Logic
        private bool _isPunching = false;

        // Animation states
        private const string ANIM_SHRINK = "tile_shrink";

        private void Awake()
        {
            this._myColliders = new(this.GetComponentsInChildren<BoxCollider2D>(true));

            this._contactFilter = new ContactFilter2D();
            this._contactFilter.SetLayerMask(LayerMask.GetMask("Tiles", "Blocking"));
            this._contactFilter.useLayerMask = true;
            this._contactFilter.useTriggers = false;
        }

        private void Update()
        {
            if (this._hasStartedDragging && this._currentEventData != null)
            {
                this.OnStartAndUpdateDrag();
            }
        }

        public void Init(int tileId, TileColor tileColor, int dropsLeft, int iceCracksLeft, bool isEmptyTile, AxisAlignEnum axisAlignEnum, int fogDropsLeft)
        {
            this.TileShape = DTileShape.GetDataById(tileId).Value.Shape;
            this.TileColor = tileColor;
            this._dropsLeft = dropsLeft;
            this._isEmptyTile = isEmptyTile;
            this._axisAlignEnum = axisAlignEnum;

            // Update the tile sprite
            if (!isEmptyTile)
            {
                CommonUtil.UpdateSprite(this.SpriteRenderer, string.Format("images/tiles/tile_{0}_{1}.png", tileId.ToString(), tileColor.ToString().ToLowerInvariant()));
            }

            // Update the axis align tile sprites (if any)
            this.HoritzontalAxisAlignSpriteRenderer.gameObject.SetActive(this._axisAlignEnum == AxisAlignEnum.HORIZONTAL);
            this.VerticalAxisAlignSpriteRenderer.gameObject.SetActive(this._axisAlignEnum == AxisAlignEnum.VERTICAL);

            // Logic for ice and fog blocks
            // Fog blocks cannot contain ice blocks!!
            this._iceCracksLeft = iceCracksLeft;
            this._fogDropsLeft = fogDropsLeft;
            if (isEmptyTile)
            {
                this.OverlaidSpriteRenderer.gameObject.SetActive(true);
                this.IceCracksLeftTMP.gameObject.SetActive(false);
                this.DropsLeftTMP.gameObject.SetActive(false);
                CommonUtil.UpdateSprite(this.OverlaidSpriteRenderer, string.Format("images/tiles/tile_{0}_black.png", tileId.ToString())); // TODO: images/empty_tiles/empty_tile_{0}.png
            }
            else if (iceCracksLeft > 0)
            {
                this.OverlaidSpriteRenderer.gameObject.SetActive(true);
                this.IceCracksLeftTMP.gameObject.SetActive(true);
                this.RefreshIceCracksLeftText();
                this.DropsLeftTMP.gameObject.SetActive(false);
                CommonUtil.UpdateSprite(this.OverlaidSpriteRenderer, string.Format("images/ice_tiles/ice_tile_{0}.png", tileId.ToString()));

                GridManager.Instance.OnBathTileCompleted += this.OnBathTileCompleted;
            }
            else if (fogDropsLeft > 0)
            {
                this.OverlaidSpriteRenderer.gameObject.SetActive(true);
                this.IceCracksLeftTMP.gameObject.SetActive(true);
                this.RefreshFogDropsLeftText();
                this.DropsLeftTMP.gameObject.SetActive(false);
                CommonUtil.UpdateSprite(this.OverlaidSpriteRenderer, string.Format("images/tiles/tile_{0}_black.png", tileId.ToString())); // TODO: images/ice_tiles/fog_tile_{0}.png

                GridManager.Instance.OnBathTileCompleted += this.OnBathTileCompleted;
            }
            else
            {
                this.IceCracksLeftTMP.gameObject.SetActive(false);
                this.OverlaidSpriteRenderer.gameObject.SetActive(false);
            }

            this.RefreshDropsLeftText();
        }

        private void RefreshIceCracksLeftText()
        {
            this.IceCracksLeftTMP.text = this._iceCracksLeft.ToString();
        }

        private void RefreshFogDropsLeftText()
        {
            this.IceCracksLeftTMP.text = this._fogDropsLeft.ToString();
        }

        private void RefreshDropsLeftText()
        {
            this.DropsLeftTMP.text = this._dropsLeft.ToString();
        }

        public void LinkWith(BathSlideTile partner)
        {
            if (!partner || partner == this || this._partner || partner._partner || this._isEmptyTile || partner._isEmptyTile)
            {
                throw new System.InvalidOperationException("A bath can belong to only one pair of distinct coloured baths.");
            }

            var grid = GridManager.Instance;
            this._partnerOffset = partner.GetAnchor(grid) - this.GetAnchor(grid);
            partner._partnerOffset = -this._partnerOffset;
            this._partner = partner;
            partner._partner = this;
            this._chain = partner._chain = BathChain.Create(this, partner, this.SpriteRenderer);
        }

        private void Unlink()
        {
            if (this._chain)
            {
                this._chain.SetActive(false);
                Destroy(this._chain);
                this._chain = null;
            }

            if (this._partner)
            {
                this._partner._partner = null;
                this._partner._chain = null;
                this._partner = null;
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (s_currentPointerId != InvalidPointerId || !this.CanMove || (this._partner && !this._partner.CanMove))
            {
                return;
            }

            SoundManager.Instance.PlayAudioPlaybackInfoAsync(this.DragSfx, false, Vector3.zero).Forget();
            this.TryPunchTile().Forget();
            if (this._partner)
            {
                this._partner.TryPunchTile().Forget();
            }

            s_currentPointerId = eventData.pointerId;
            CurrentDraggedTile = this;
            this._lastDragCell = null;
            this.ToggleDrops(true);
        }

        private void ToggleDrops(bool enabled)
        {
            var grid = GridManager.Instance;
            var sameColor = this._partner && this._partner.TileColor == this.TileColor;
            grid.ToggleDropColor(this.TileColor, enabled && (this.CanDropIn || (sameColor && this._partner.CanDropIn)));
            if (this._partner && !sameColor)
            {
                grid.ToggleDropColor(this._partner.TileColor, enabled && this._partner.CanDropIn);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (CurrentDraggedTile != this || s_currentPointerId != eventData.pointerId)
            {
                return;
            }

            if (!this._hasStartedDragging)
            {
                this._hasStartedDragging = true;
                this._dragOffset = this.transform.position - this.GetWorldPosition(eventData);
            }

            this._currentEventData = eventData;
        }

        private void OnStartAndUpdateDrag()
        {
            var delta = this.GetWorldPosition(this._currentEventData) - this.transform.position + this._dragOffset;
            this.MoveTowardsPointer(delta);

            var grid = GridManager.Instance;
            var cell = this.GetAnchor(grid);
            if (cell == this._lastDragCell)
            {
                return;
            }

            this._lastDragCell = cell;
            grid.ResetHighlightsForAllTiles();
            grid.HighlightBackgroundTilesForTile(this, cell);
            if (this._partner)
            {
                grid.HighlightBackgroundTilesForTile(this._partner, cell + this._partnerOffset);
            }
        }

        private Vector2Int GetAnchor(GridManager grid)
        {
            return grid.GetNearestTileYX(grid.TileContainer.InverseTransformPoint(this.BottomLeftTransform.position));
        }

        private void MoveTowardsPointer(Vector2 delta)
        {
            if (this._axisAlignEnum == AxisAlignEnum.VERTICAL || this._partner?._axisAlignEnum == AxisAlignEnum.VERTICAL)
            {
                delta.x = 0f;
            }
            if (this._axisAlignEnum == AxisAlignEnum.HORIZONTAL || this._partner?._axisAlignEnum == AxisAlignEnum.HORIZONTAL)
            {
                delta.y = 0f;
            }

            delta = Vector2.ClampMagnitude(delta, this._dragSpeed);
            // Cast the whole pair, then slide the remaining motion along the closest obstacle.
            for (var pass = 0; pass < 2 && delta.sqrMagnitude > 0f; pass++)
            {
                var hit = new RaycastHit2D { distance = float.MaxValue };
                this.FindClosestHit(delta, ref hit);
                if (this._partner)
                {
                    this._partner.FindClosestHit(delta, ref hit);
                }

                var move = hit.collider ? delta.normalized * Mathf.Max(0f, hit.distance - this._slowDownAmount) : delta;
                this.transform.position += (Vector3)move;
                if (this._partner)
                {
                    this._partner.transform.position += (Vector3)move;
                }

                if (!hit.collider)
                {
                    return;
                }

                Physics2D.SyncTransforms();
                // An axis-locked pair cannot slide along the perpendicular axis.
                if (delta.x == 0f || delta.y == 0f)
                {
                    return;
                }

                var remainder = delta - move;
                delta = remainder - hit.normal * Vector2.Dot(remainder, hit.normal);
            }
        }

        private void FindClosestHit(Vector2 delta, ref RaycastHit2D closest)
        {
            // Both colours become triggers during a linked drag. Each bath still blocks
            // against the other colour, even when the partner could collect that dog.
            this._contactFilter.useTriggers = this._partner != null;
            foreach (var collider in this._myColliders)
            {
                collider.Cast(delta, this._contactFilter, this._hits, delta.magnitude);
                foreach (var hit in this._hits)
                {
                    if (hit.distance >= closest.distance || hit.transform.IsChildOf(this.transform)
                        || (this._partner && hit.transform.IsChildOf(this._partner.transform)))
                    {
                        continue;
                    }

                    if (hit.collider.isTrigger)
                    {
                        var animal = hit.collider.GetComponentInParent<AnimalDrop>();
                        if (!animal || (animal.TileColor == this.TileColor && this.CanDropIn))
                        {
                            continue;
                        }
                    }

                    closest = hit;
                }
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (CurrentDraggedTile != this || s_currentPointerId != eventData.pointerId)
            {
                return;
            }

            SoundManager.Instance.PlayAudioPlaybackInfoAsync(this.ReleaseSfx, false, Vector3.zero).Forget();
            this.ForceSnapToGrid();
            this.TryPunchTile().Forget();
            if (this._partner)
            {
                this._partner.TryPunchTile().Forget();
            }
        }

        private Vector3 GetWorldPosition(PointerEventData eventData)
        {
            var mainCam = Camera.main;
            var plane = new Plane(Vector3.back, this.transform.position);
            var ray = mainCam.ScreenPointToRay(eventData.position);
            plane.Raycast(ray, out var distance);
            return ray.GetPoint(distance);
        }

        public void ForceSnapToGrid()
        {
            if (this._partner && CurrentDraggedTile == this._partner)
            {
                this._partner.ForceSnapToGrid();
                return;
            }

            var grid = GridManager.Instance;
            var cell = this.GetAnchor(grid);
            var partner = this._partner;
            grid.SnapToGrid(this, cell);
            if (partner)
            {
                grid.SnapToGrid(partner, cell + this._partnerOffset);
            }

            if (CurrentDraggedTile != this)
            {
                return;
            }

            this.StopDrag();
            grid.ResetHighlightsForAllTiles();

            // A quick release can snap a dog under a bath between physics ticks.
            // Resolve both footprints even if the first collection breaks the link.
            this.CollectAtAnchor(grid, cell);
            if (partner)
            {
                partner.CollectAtAnchor(grid, cell + this._partnerOffset);
            }
        }

        private void CollectAtAnchor(GridManager grid, Vector2Int anchor)
        {
            for (var y = 0; y < this.TileShape.Height && this.CanDropIn; y++)
            {
                for (var x = 0; x < this.TileShape.Width && this.CanDropIn; x++)
                {
                    if (this.TileShape[y][x] && grid.AnimalDropPositionDict.TryGetValue(anchor + new Vector2Int(x, y), out var dog))
                    {
                        dog.Drop(this).Forget();
                    }
                }
            }
        }

        private void StopDrag()
        {
            CurrentDraggedTile = null;
            s_currentPointerId = InvalidPointerId;
            this._hasStartedDragging = false;
            this._currentEventData = null;
            if (GridManager.Instance)
            {
                this.ToggleDrops(false);
            }
        }

        public void HandleAnimalDropped()
        {
            this._dropsLeft--;

            if (this._dropsLeft < 0)
            {
                return;
            }

            this.TryPunchDropsLeftText().Forget();

            this.RefreshDropsLeftText();

            if (this._dropsLeft == 0)
            {
                this.ForceSnapToGrid();
                this.Unlink();
                GridManager.Instance.OnBathTileComplete();

                this.HandleDestroyTile().Forget();
            }
        }

        public Transform GetNearestDropTransform(Vector3 position)
        {
            var minDistance = float.MaxValue;
            var nearestTransform = this.DropTransforms[0]; // Will always have at least 1 drop transform
            foreach (var t in this.DropTransforms)
            {
                var dist = Vector3.Distance(position, t.position);
                if (dist < minDistance)
                {
                    minDistance = dist;
                    nearestTransform = t;
                }
            }

            return nearestTransform;
        }

        public void OnBathTileCompleted()
        {
            if (this._iceCracksLeft == 0 && this._fogDropsLeft == 0)
            {
                return;
            }
            else if (this._iceCracksLeft > 0)
            {
                this._iceCracksLeft--;
                this.RefreshIceCracksLeftText();

                SpawnManager.Instance.SpawnShatterVfx(this.transform.position).Forget();
                SoundManager.Instance.PlayAudioPlaybackInfoAsync(this.IceShatterSfx, false, Vector3.zero).Forget();

                if (this._iceCracksLeft == 0)
                {
                    GridManager.Instance.OnBathTileCompleted -= this.OnBathTileCompleted;
                    this.OverlaidSpriteRenderer.gameObject.SetActive(false);
                    this.IceCracksLeftTMP.gameObject.SetActive(false);
                    this.RefreshDropsLeftText();
                    this.DropsLeftTMP.gameObject.SetActive(true);
                }
            }
            else if (this._fogDropsLeft > 0)
            {
                this._fogDropsLeft--;
                this.RefreshFogDropsLeftText();

                SpawnManager.Instance.SpawnShatterVfx(this.transform.position).Forget();
                SoundManager.Instance.PlayAudioPlaybackInfoAsync(this.FogDissolveSfx, false, Vector3.zero).Forget();

                if (this._fogDropsLeft == 0)
                {
                    GridManager.Instance.OnBathTileCompleted -= this.OnBathTileCompleted;
                    this.OverlaidSpriteRenderer.gameObject.SetActive(false);
                    this.IceCracksLeftTMP.gameObject.SetActive(false);
                    this.RefreshDropsLeftText();
                    this.DropsLeftTMP.gameObject.SetActive(true);
                }
            }

            
        }

        private async UniTaskVoid HandleDestroyTile()
        {
            GridManager.Instance.ResetHighlightsForAllTiles();

            await UniTask.WaitForSeconds(1.5f); // Delay to let the animal drop and splash vfx to play
            if (!this)
            {
                Destroy(this.gameObject);
                return;
            }

            // Play shrink animation and then destroy
            GridManager.Instance.ResetHighlightsForAllTiles();
            this.TileAnimator.Play(ANIM_SHRINK);
            var stateInfo = this.TileAnimator.GetCurrentAnimatorStateInfo(0);
            while (!stateInfo.IsName(ANIM_SHRINK))
            {
                await UniTask.Yield();
                if (!this)
                {
                    Destroy(this.gameObject);
                    return;
                }

                stateInfo = this.TileAnimator.GetCurrentAnimatorStateInfo(0);
            }

            while (stateInfo.IsName(ANIM_SHRINK) && stateInfo.normalizedTime < 1f)
            {
                await UniTask.Yield();
                if (!this)
                {
                    Destroy(this.gameObject);
                    return;
                }

                stateInfo = this.TileAnimator.GetCurrentAnimatorStateInfo(0);
            }

            Destroy(this.gameObject);
        }

        private void OnDisable()
        {
            if (CurrentDraggedTile == this)
            {
                this.StopDrag();
            }
            this.Unlink();
            if (GridManager.Instance)
            {
                GridManager.Instance.OnBathTileCompleted -= this.OnBathTileCompleted;
            }
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus && CurrentDraggedTile == this)
            {
                this.ForceSnapToGrid();
            }
        }

        private async UniTask TryPunchTile()
        {
            if (this._isPunching)
            {
                return;
            }

            if (this._dropsLeft > 0 && this.CanMove)
            {
                this._isPunching = true;

                // Keep the collision footprint and snap anchor stable during the punch.
                var visual = this.SpriteRenderer.transform;
                var scale = visual.localScale;
                await visual.DOPunchScale(Vector3.one * 0.05f, 0.1f);
                if (!this) return;
                visual.localScale = scale;

                this._isPunching = false;
            }
        }

        private async UniTask TryPunchDropsLeftText()
        {
            if (this._dropsLeft > 0 && this.CanMove)
            {
                // Punch animation on move
                await this.DropsLeftTMP.transform.DOPunchScale(Vector3.one * 0.5f, 0.1f);
                if (!this) return;
                this.DropsLeftTMP.transform.localScale = Vector3.one;
            }
        }
    }
}