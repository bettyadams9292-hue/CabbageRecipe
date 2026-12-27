/**
 * Draws the scene through a look (looks.ts): environment reflections, bloom and
 * a colour grade. GameRenderer only builds one of these when a look is chosen;
 * otherwise the scene is drawn directly, exactly as before.
 */
import * as THREE from 'three';
import { EffectComposer } from 'three/examples/jsm/postprocessing/EffectComposer.js';
import { RenderPass } from 'three/examples/jsm/postprocessing/RenderPass.js';
import { UnrealBloomPass } from 'three/examples/jsm/postprocessing/UnrealBloomPass.js';
import { FullScreenQuad, Pass } from 'three/examples/jsm/postprocessing/Pass.js';
import type { EnvSpec, Look, RGB } from './looks';

const col = (c: RGB): THREE.Color => new THREE.Color(c[0], c[1], c[2]);
const vec = (c: RGB): THREE.Vector3 => new THREE.Vector3(c[0], c[1], c[2]);

/** The final colour grade. Runs after tone mapping, on the picture as the screen will show it. */
const GradeShader = {
  uniforms: {
    tDiffuse: { value: null as THREE.Texture | null },
    toneMappingExposure: { value: 1 },
    uTexel: { value: new THREE.Vector2(1 / 1280, 1 / 720) },
    uTime: { value: 0 },
    uContrast: { value: 1 },
    uSaturation: { value: 1 },
    uShadowTint: { value: new THREE.Vector3(0.5, 0.5, 0.5) },
    uHighlightTint: { value: new THREE.Vector3(0.5, 0.5, 0.5) },
    uTintAmount: { value: 0 },
    uLift: { value: new THREE.Vector3(0, 0, 0) },
    uVignette: { value: 0 },
    uGrain: { value: 0 },
    uEdges: { value: 0 },
    uPosterize: { value: 0 },
  },
  vertexShader: /* glsl */ `
    precision highp float;
    uniform mat4 modelViewMatrix;
    uniform mat4 projectionMatrix;
    attribute vec3 position;
    attribute vec2 uv;
    varying vec2 vUv;
    void main() {
      vUv = uv;
      gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0);
    }`,
  fragmentShader: /* glsl */ `
    precision highp float;
    uniform sampler2D tDiffuse;
    #include <tonemapping_pars_fragment>
    #include <colorspace_pars_fragment>
    uniform vec2 uTexel;
    uniform float uTime;
    uniform float uContrast;
    uniform float uSaturation;
    uniform vec3 uShadowTint;
    uniform vec3 uHighlightTint;
    uniform float uTintAmount;
    uniform vec3 uLift;
    uniform float uVignette;
    uniform float uGrain;
    uniform float uEdges;
    uniform float uPosterize;
    varying vec2 vUv;

    float luma(vec3 c) { return dot(c, vec3(0.2126, 0.7152, 0.0722)); }

    // What three.js's OutputPass did as a pass of its own: tone mapping, then the screen's colour space.
    vec3 toScreen(vec3 c) {
      #ifdef LINEAR_TONE_MAPPING
        c = LinearToneMapping(c);
      #elif defined(REINHARD_TONE_MAPPING)
        c = ReinhardToneMapping(c);
      #elif defined(CINEON_TONE_MAPPING)
        c = CineonToneMapping(c);
      #elif defined(ACES_FILMIC_TONE_MAPPING)
        c = ACESFilmicToneMapping(c);
      #elif defined(AGX_TONE_MAPPING)
        c = AgXToneMapping(c);
      #elif defined(NEUTRAL_TONE_MAPPING)
        c = NeutralToneMapping(c);
      #endif
      #ifdef SRGB_TRANSFER
        c = sRGBTransferOETF(vec4(c, 1.0)).rgb;
      #endif
      return c;
    }
    vec3 tap(vec2 uv) { return toScreen(texture2D(tDiffuse, uv).rgb); }
    float hash(vec2 p) {
      p = fract(p * vec2(123.34, 456.21));
      p += dot(p, p + 45.32);
      return fract(p.x * p.y);
    }

    void main() {
      vec3 c = tap(vUv);

      // Ink lines: where brightness changes sharply between neighbours.
      if (uEdges > 0.0) {
        vec2 t = uTexel * 1.25;
        float l00 = luma(tap(vUv + vec2(-t.x, -t.y)));
        float l10 = luma(tap(vUv + vec2( t.x, -t.y)));
        float l01 = luma(tap(vUv + vec2(-t.x,  t.y)));
        float l11 = luma(tap(vUv + vec2( t.x,  t.y)));
        float e = abs(l00 - l11) + abs(l10 - l01);
        c *= 1.0 - uEdges * smoothstep(0.16, 0.42, e);
      }

      float l = luma(c);
      c += (mix(uShadowTint, uHighlightTint, smoothstep(0.0, 0.9, l)) - 0.5) * uTintAmount * (0.35 + 0.65 * sin(3.14159 * clamp(l, 0.0, 1.0)) + 0.25 * (1.0 - l));
      c = (c - 0.5) * uContrast + 0.5;
      c = mix(vec3(luma(c)), c, uSaturation);
      c = max(c, 0.0);

      if (uPosterize > 0.0) {
        vec3 stepped = floor(c * uPosterize + 0.5) / uPosterize;
        c = mix(c, stepped, 0.5);
      }

      c = c + uLift * (1.0 - c);

      float d = distance(vUv, vec2(0.5));
      c *= 1.0 - uVignette * smoothstep(0.32, 0.82, d);

      if (uGrain > 0.0) {
        float n = hash(vUv / uTexel + fract(uTime * 7.0) * 61.0) - 0.5;
        c += n * uGrain * (1.0 - 0.6 * l);
      }

      gl_FragColor = vec4(clamp(c, 0.0, 1.0), 1.0);
    }`,
};

/** What the street reflects by day: a soft, bright overcast sky. */
const DAY_ENV: EnvSpec = {
  sky: [0.5, 0.55, 0.62],
  horizon: [0.62, 0.62, 0.6],
  ground: [0.12, 0.11, 0.1],
  panels: [{ pos: [0, 9, 0], size: [10, 10], color: [0.92, 0.94, 0.97], power: 1.2 }],
  intensity: 0.8,
};

export class PostFX {
  private readonly composer: EffectComposer;
  private readonly renderPass: RenderPass;
  private readonly bloom: UnrealBloomPass;
  private readonly grade: GradePass;
  private readonly pmrem: THREE.PMREMGenerator;
  private envOut: THREE.Texture | null = null;
  private envIn: THREE.Texture | null = null;
  /** A grey British daytime sky, baked the first time the sun's up (setDaylight). */
  private envDay: THREE.Texture | null = null;
  private interior = false;
  private sun = 0;
  private readonly baseExposure: number;

  constructor(
    private readonly renderer: THREE.WebGLRenderer,
    private readonly scene: THREE.Scene,
    camera: THREE.Camera,
    readonly look: Look,
    antialias: boolean,
  ) {
    this.baseExposure = renderer.toneMappingExposure;
    renderer.toneMappingExposure = this.baseExposure * look.grade.exposure;

    const size = renderer.getDrawingBufferSize(new THREE.Vector2());
    const target = new THREE.WebGLRenderTarget(size.x, size.y, { type: THREE.HalfFloatType, samples: antialias ? 4 : 0 });
    this.composer = new EffectComposer(renderer, target);
    this.renderPass = new RenderPass(scene, camera);
    this.bloom = new UnrealBloomPass(new THREE.Vector2(size.x, size.y), look.bloom.strength, look.bloom.radius, look.bloom.threshold);
    if (!antialias) {
      // Below high quality the glow is worked out at half the size (its own blur chain halves it again): a soft
      // glow looks the same, and its eleven passes cost about a quarter as much, which phones feel most.
      const setSize = this.bloom.setSize.bind(this.bloom);
      this.bloom.setSize = (w: number, h: number) => setSize(Math.max(2, Math.round(w / 2)), Math.max(2, Math.round(h / 2)));
      this.bloom.setSize(size.x, size.y);
    }
    this.grade = new GradePass();
    this.composer.addPass(this.renderPass);
    this.composer.addPass(this.bloom);
    // Tone mapping and the screen's colour space are done in the grade (GradePass): a full-screen pass fewer.
    this.composer.addPass(this.grade);

    const g = look.grade;
    const u = this.grade.uniforms;
    u.uContrast.value = g.contrast;
    u.uSaturation.value = g.saturation;
    u.uShadowTint.value = vec(g.shadowTint);
    u.uHighlightTint.value = vec(g.highlightTint);
    u.uTintAmount.value = g.tintAmount;
    u.uLift.value = vec(g.lift);
    u.uVignette.value = g.vignette;
    u.uGrain.value = g.grain;
    u.uEdges.value = g.edges;
    u.uPosterize.value = g.posterize;
    u.uTexel.value = new THREE.Vector2(1 / size.x, 1 / size.y);

    this.pmrem = new THREE.PMREMGenerator(renderer);
    this.setInterior(false);
  }

  /** Reflect the street or a room. */
  setInterior(interior: boolean): void {
    this.interior = interior;
    const spec = interior ? this.look.indoors : this.look.outdoors;
    if (interior) this.envIn ??= this.bake(spec);
    else this.envOut ??= this.bake(spec);
    this.scene.environment = interior ? this.envIn : this.envOut;
    this.scene.environmentIntensity = spec.intensity;
    this.setDaylight(this.sun, 0, true);
  }

  /**
   * The time of day outdoors (world/daylight.ts): by day the street reflects a grey sky instead of lamps, the
   * look's teal-and-amber grade and the glow ease off, and exposure comes down a touch so daylight doesn't burn
   * out. Rooms keep the night's settings.
   */
  setDaylight(sun: number, golden: number, force = false): void {
    if (!force && Math.abs(sun - this.sun) < 0.004) return;
    this.sun = sun;
    const day = this.interior ? 0 : sun;
    const g = this.look.grade;
    this.renderer.toneMappingExposure = this.baseExposure * g.exposure * (1 - 0.2 * day);
    this.grade.uniforms.uTintAmount.value = g.tintAmount * (1 - 0.55 * day) + 0.04 * golden * (1 - day);
    this.bloom.strength = this.look.bloom.strength * (1 - 0.5 * day);
    if (this.interior) return;
    if (day > 0.5) {
      this.envDay ??= this.bake(DAY_ENV);
      this.scene.environment = this.envDay;
      this.scene.environmentIntensity = DAY_ENV.intensity;
    } else {
      this.scene.environment = this.envOut;
      this.scene.environmentIntensity = this.look.outdoors.intensity;
    }
  }

  /** A tiny scene of sky, ground and glowing panels, blurred into a reflection map. */
  private bake(spec: EnvSpec): THREE.Texture {
    const env = new THREE.Scene();
    const sky = new THREE.Mesh(
      new THREE.SphereGeometry(40, 24, 12),
      new THREE.ShaderMaterial({
        side: THREE.BackSide,
        uniforms: { uSky: { value: col(spec.sky) }, uHorizon: { value: col(spec.horizon) }, uGround: { value: col(spec.ground) } },
        vertexShader: 'varying vec3 vDir; void main() { vDir = normalize(position); gl_Position = projectionMatrix * modelViewMatrix * vec4(position, 1.0); }',
        fragmentShader:
          'uniform vec3 uSky; uniform vec3 uHorizon; uniform vec3 uGround; varying vec3 vDir; void main() { float h = normalize(vDir).y; vec3 c = h > 0.0 ? mix(uHorizon, uSky, smoothstep(0.0, 0.55, h)) : mix(uHorizon, uGround, smoothstep(0.0, 0.25, -h)); gl_FragColor = vec4(c, 1.0); }',
      }),
    );
    env.add(sky);
    for (const p of spec.panels) {
      const m = new THREE.Mesh(new THREE.PlaneGeometry(p.size[0], p.size[1]), new THREE.MeshBasicMaterial({ color: col(p.color).multiplyScalar(p.power), side: THREE.DoubleSide }));
      m.position.set(p.pos[0], p.pos[1], p.pos[2]);
      m.lookAt(0, 1, 0);
      env.add(m);
    }
    const tex = this.pmrem.fromScene(env, 0.035).texture;
    env.traverse((o: THREE.Object3D) => {
      const mesh = o as THREE.Mesh;
      if (mesh.geometry) mesh.geometry.dispose();
      if (mesh.material) (mesh.material as THREE.Material).dispose();
    });
    return tex;
  }

  /** Where the scene is drawn before the look goes over it (shaders are compiled differently for it than for the screen). */
  get sceneTarget(): THREE.WebGLRenderTarget {
    return this.composer.readBuffer;
  }

  setSize(width: number, height: number, pixelRatio: number): void {
    this.composer.setPixelRatio(pixelRatio);
    this.composer.setSize(width, height);
    this.grade.uniforms.uTexel.value = new THREE.Vector2(1 / Math.max(1, width * pixelRatio), 1 / Math.max(1, height * pixelRatio));
  }

  render(camera: THREE.Camera, time: number): void {
    this.renderPass.camera = camera;
    this.grade.uniforms.uTime.value = time;
    this.composer.render();
  }

  dispose(): void {
    this.renderer.toneMappingExposure = this.baseExposure;
    this.scene.environment = null;
    this.envOut?.dispose();
    this.envIn?.dispose();
    this.envDay?.dispose();
    this.pmrem.dispose();
    this.composer.dispose();
  }
}

/**
 * The look's last pass: three.js's OutputPass (tone mapping, then the screen's colour space) and the colour grade
 * in one full-screen draw, where they were two (each read and wrote every pixel on the screen every frame). The
 * grade does OutputPass's work on each colour it reads, with the same defines and exposure, so the picture is the
 * same.
 */
class GradePass extends Pass {
  readonly uniforms = THREE.UniformsUtils.clone(GradeShader.uniforms) as typeof GradeShader.uniforms;
  private readonly material = new THREE.RawShaderMaterial({
    name: 'GradeShader',
    uniforms: this.uniforms,
    vertexShader: GradeShader.vertexShader,
    fragmentShader: GradeShader.fragmentShader,
  });
  private readonly fsQuad = new FullScreenQuad(this.material);
  private colorSpace: string | null = null;
  private toneMapping: THREE.ToneMapping | null = null;

  render(renderer: THREE.WebGLRenderer, writeBuffer: THREE.WebGLRenderTarget, readBuffer: THREE.WebGLRenderTarget): void {
    this.uniforms.tDiffuse.value = readBuffer.texture;
    this.uniforms.toneMappingExposure.value = renderer.toneMappingExposure;
    // As OutputPass: the defines follow the renderer's tone mapping and colour space.
    if (this.colorSpace !== renderer.outputColorSpace || this.toneMapping !== renderer.toneMapping) {
      this.colorSpace = renderer.outputColorSpace;
      this.toneMapping = renderer.toneMapping;
      const d: Record<string, string> = {};
      if (THREE.ColorManagement.getTransfer(this.colorSpace) === THREE.SRGBTransfer) d.SRGB_TRANSFER = '';
      const tm = TONE_DEFINES.get(this.toneMapping);
      if (tm) d[tm] = '';
      this.material.defines = d;
      this.material.needsUpdate = true;
    }
    renderer.setRenderTarget(this.renderToScreen ? null : writeBuffer);
    if (!this.renderToScreen && this.clear) renderer.clear(renderer.autoClearColor, renderer.autoClearDepth, renderer.autoClearStencil);
    this.fsQuad.render(renderer);
  }

  dispose(): void {
    this.material.dispose();
    this.fsQuad.dispose();
  }
}

/** OutputPass's names for the tone mappings. */
const TONE_DEFINES = new Map<THREE.ToneMapping, string>([
  [THREE.LinearToneMapping, 'LINEAR_TONE_MAPPING'],
  [THREE.ReinhardToneMapping, 'REINHARD_TONE_MAPPING'],
  [THREE.CineonToneMapping, 'CINEON_TONE_MAPPING'],
  [THREE.ACESFilmicToneMapping, 'ACES_FILMIC_TONE_MAPPING'],
  [THREE.AgXToneMapping, 'AGX_TONE_MAPPING'],
  [THREE.NeutralToneMapping, 'NEUTRAL_TONE_MAPPING'],
]);
