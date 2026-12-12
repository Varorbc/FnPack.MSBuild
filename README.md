# FnPack.MSBuild

[![NuGet](https://img.shields.io/nuget/v/FnPack.MSBuild.svg)](https://www.nuget.org/packages/FnPack.MSBuild)

将 .NET 发布产物自动打包为飞牛应用的 MSBuild 任务。安装后在 `Publish` 之后自动把发布产物打包成 `.fpk`。

## 安装

```shell
dotnet add package FnPack.MSBuild
```

## 快速开始

1. 准备飞牛应用目录（含 `manifest`、`cmd`、`config` 等）。

2. 在项目文件中指定应用目录和版本号：

   ```xml
   <PropertyGroup>
     <PackageVersion>1.0.0</PackageVersion>
     <FnPackAppDir>$(MSBuildProjectDirectory)/fpk</FnPackAppDir>
   </PropertyGroup>

   <ItemGroup>
     <PackageReference Include="FnPack.MSBuild" Version="1.0.0" PrivateAssets="all" />
   </ItemGroup>
   ```

3. 按目标架构发布：

   ```shell
   dotnet publish -c Release -r linux-x64
   ```

   多目标框架项目需额外指定 `-f <tfm>`；arm64 使用 `-r linux-arm64`。发布成功后在 publish 目录下自动生成 `<appname>-x86.fpk` 或 `<appname>-arm.fpk`（仅 `linux-x64` / `linux-arm64` 发布时打包）。

## 属性

| 属性 | 必填 | 说明 |
| --- | --- | --- |
| `FnPackAppDir` | 是 | 飞牛应用模板目录，包含 `manifest`、`cmd`、`config` 等 |
| `FnPackServerDir` | 否 | 发布产物填充目录，默认 `$(PublishDir)fnpack/app/server` |
| `FnPackOutputDir` | 否 | 飞牛应用输出目录，默认 `$(PublishDir)` |
| `FnPackSkipBuild` | 否 | 设为 `true` 时跳过 `PackFpk`，不复制发布产物也不生成 fpk |
| `PackageVersion` | 否 | 写入 manifest 的 `version` 字段，默认 `1.0.0` |

## 支持平台

打包宿主支持 win-x64、linux-x64、linux-arm64、osx-x64、osx-arm64；仅当发布 RID 为 `linux-x64` 或 `linux-arm64` 时生成 fpk（fnOS 仅支持 x86/arm），其他 RID 自动跳过。

## 相关链接

- [fnOS 开发者文档](https://developer.fnnas.com/docs/guide/)