// Private build helper. Decode the top BC7 mip with Windows' software D3D11 device.
// Stdin: [width, height, blocks] (little-endian uint32 dimensions). Stdout: RGBA8.
// No game code, files, external services or device-specific drivers are needed here.
#include <d3d11.h>
#include <d3dcompiler.h>
#include <wrl/client.h>
#include <cstdio>
#include <vector>
#include <fcntl.h>
#include <io.h>

using Microsoft::WRL::ComPtr;

static void Check(HRESULT result) {
    if (FAILED(result)) throw result;
}

struct Decoder {
    ComPtr<ID3D11Device> device;
    ComPtr<ID3D11DeviceContext> context;
    ComPtr<ID3D11ComputeShader> shader;

    Decoder() {
        D3D_FEATURE_LEVEL level = D3D_FEATURE_LEVEL_11_0;
        Check(D3D11CreateDevice(nullptr, D3D_DRIVER_TYPE_WARP, nullptr, 0, &level, 1,
              D3D11_SDK_VERSION, &device, nullptr, &context));
        constexpr char program[] = R"(
            Texture2D<float4> image : register(t0);
            RWTexture2D<unorm float4> outputPixels : register(u0);
            [numthreads(8, 8, 1)]
            void main(uint3 pixel : SV_DispatchThreadID) {
                uint w, h;
                image.GetDimensions(w, h);
                if (pixel.x < w && pixel.y < h) outputPixels[pixel.xy] = image.Load(int3(pixel.xy, 0));
            })";
        ComPtr<ID3DBlob> code;
        Check(D3DCompile(program, sizeof(program)-1, nullptr, nullptr, nullptr, "main", "cs_5_0", 0, 0, &code, nullptr));
        Check(device->CreateComputeShader(code->GetBufferPointer(), code->GetBufferSize(), nullptr, &shader));
    }

    void Decode(UINT width, UINT height) {
        if (!width || !height || width > 4096 || height > 4096) throw E_INVALIDARG;
        const UINT pitch = ((width + 3) / 4) * 16;
        std::vector<BYTE> pixels(pitch * ((height + 3) / 4));
        if (std::fread(pixels.data(), 1, pixels.size(), stdin) != pixels.size()) throw E_FAIL;
        D3D11_TEXTURE2D_DESC spec{};
        spec.Width = (width + 3) & ~3u;
        spec.Height = (height + 3) & ~3u;
        spec.ArraySize = spec.MipLevels = spec.SampleDesc.Count = 1;
        spec.Format = DXGI_FORMAT_BC7_UNORM;
        spec.BindFlags = D3D11_BIND_SHADER_RESOURCE;
        D3D11_SUBRESOURCE_DATA data{ pixels.data(), pitch, 0 };
        ComPtr<ID3D11Texture2D> source, rgba, staging;
        ComPtr<ID3D11ShaderResourceView> input;
        ComPtr<ID3D11UnorderedAccessView> output;
        Check(device->CreateTexture2D(&spec, &data, &source));
        Check(device->CreateShaderResourceView(source.Get(), nullptr, &input));
        spec.Format = DXGI_FORMAT_R8G8B8A8_UNORM;
        spec.BindFlags = D3D11_BIND_UNORDERED_ACCESS;
        Check(device->CreateTexture2D(&spec, nullptr, &rgba));
        Check(device->CreateUnorderedAccessView(rgba.Get(), nullptr, &output));
        context->CSSetShader(shader.Get(), nullptr, 0);
        context->CSSetShaderResources(0, 1, input.GetAddressOf());
        context->CSSetUnorderedAccessViews(0, 1, output.GetAddressOf(), nullptr);
        context->Dispatch((width + 7) / 8, (height + 7) / 8, 1);
        context->ClearState();
        spec.BindFlags = 0;
        spec.Usage = D3D11_USAGE_STAGING;
        spec.CPUAccessFlags = D3D11_CPU_ACCESS_READ;
        Check(device->CreateTexture2D(&spec, nullptr, &staging));
        context->CopyResource(staging.Get(), rgba.Get());
        D3D11_MAPPED_SUBRESOURCE map{};
        Check(context->Map(staging.Get(), 0, D3D11_MAP_READ, 0, &map));
        for (UINT y = 0; y < height; ++y) {
            const BYTE* row = static_cast<const BYTE*>(map.pData) + y * map.RowPitch;
            if (std::fwrite(row, 4, width, stdout) != width) throw E_FAIL;
        }
        context->Unmap(staging.Get(), 0);
        std::fflush(stdout);
    }
};

int main() {
    _setmode(_fileno(stdin), _O_BINARY);
    _setmode(_fileno(stdout), _O_BINARY);
    try {
        Decoder decoder;
        UINT w, h;
        while (std::fread(&w, sizeof(w), 1, stdin) == 1) {
            if (std::fread(&h, sizeof(h), 1, stdin) != 1) return 2;
            decoder.Decode(w, h);
        }
    } catch (HRESULT hr) {
        std::fprintf(stderr, "D3D11 BC7 conversion failed (0x%08lx)\n", hr);
        return 1;
    }
    return 0;
}
