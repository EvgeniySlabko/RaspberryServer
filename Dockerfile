FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

ARG REACT_APP_USE_STATIC_API_URL=false
ARG REACT_APP_API_URL=http://localhost:5028

ENV REACT_APP_USE_STATIC_API_URL=$REACT_APP_USE_STATIC_API_URL
ENV REACT_APP_API_URL=$REACT_APP_API_URL

RUN apt-get update && apt-get install -y --no-install-recommends curl \
    && curl -fsSL https://deb.nodesource.com/setup_20.x | bash - \
    && apt-get install -y --no-install-recommends nodejs \
    && rm -rf /var/lib/apt/lists/*

COPY RaspberryServer/ RaspberryServer/
COPY client/ client/

ARG CONFIGURATION=Release
WORKDIR /src/RaspberryServer
RUN dotnet publish -c $CONFIGURATION -r linux-arm -o /app/publish

# Ensure OpenCvSharp native lib is in publish output
RUN mkdir -p /app/publish/runtimes/linux-arm/native && \
    cp -v /root/.nuget/packages/opencvsharp4.runtime.linux-arm/4.11.0.20250506/runtimes/linux-arm/native/*.so /app/publish/runtimes/linux-arm/native/

# Runtime: Debian Bookworm + Bullseye repo (Pin 100) for FFmpeg 4.x, OpenEXR, libjpeg — one apt flow.
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
EXPOSE 5028
ENV ASPNETCORE_URLS=http://*:5028

RUN echo 'deb http://deb.debian.org/debian bullseye main' > /etc/apt/sources.list.d/bullseye.list && \
    printf 'Package: *\nPin: release n=bullseye\nPin-Priority: 100\n' > /etc/apt/preferences.d/bullseye.pref
RUN apt-get update && apt-get install -y --no-install-recommends \
    libexpat1 \
    libtesseract5 \
    libgtk2.0-0 \
    libgdk-pixbuf-2.0-0 \
    libcairo2 \
    libtiff6 \
    libopencv-core406 \
    libopencv-imgproc406 \
    libopencv-imgcodecs406 \
    libopencv-videoio406 \
    libopenexr25 \
    libavcodec58 \
    libavformat58 \
    libavutil56 \
    libswscale5 \
    libjpeg62-turbo \
    && rm -rf /var/lib/apt/lists/*
# libjpeg.so.8 with LIBJPEG_8.0: not in Bookworm/Bullseye; extract from Debian archive .deb (avoids multiarch-support pre-dep)
RUN apt-get update && apt-get install -y --no-install-recommends curl ca-certificates \
    && curl -sL -o /tmp/libjpeg8.deb "https://archive.debian.org/debian/pool/main/libj/libjpeg8/libjpeg8_8d-1%2Bdeb7u1_armhf.deb" \
    && dpkg-deb -x /tmp/libjpeg8.deb /tmp/libjpeg8 \
    && cp -a /tmp/libjpeg8/usr/lib/*/libjpeg.so.8* /usr/lib/arm-linux-gnueabihf/ \
    && rm -rf /tmp/libjpeg8.deb /tmp/libjpeg8 \
    && rm -rf /var/lib/apt/lists/*
RUN curl -fsSL -o /usr/local/bin/cloudflared \
    https://github.com/cloudflare/cloudflared/releases/latest/download/cloudflared-linux-arm \
    && chmod +x /usr/local/bin/cloudflared
RUN cd /usr/lib/arm-linux-gnueabihf && \
    ln -sf libtesseract.so.5 libtesseract.so.4 && \
    ln -sf libtiff.so.6 libtiff.so.5

# Ensure native libs from publish (runtimes/linux-x64/native) are found
ENV LD_LIBRARY_PATH=/app:/app/runtimes/linux-arm/native:/usr/lib/arm-linux-gnueabihf

COPY --from=build /app/publish .

# If .NET didn't place the native lib where the loader looks, expose it in /app (loader tries /app/OpenCvSharpExtern.so)
RUN if [ -f runtimes/linux-arm/native/libOpenCvSharpExtern.so ]; then cp runtimes/linux-arm/native/libOpenCvSharpExtern.so . ; fi

RUN apt-get update && apt-get install -y --no-install-recommends unzip \
    && curl -sSL https://aka.ms/getvsdbgsh | bash /dev/stdin -v latest -l /vsdbg \
    && rm -rf /var/lib/apt/lists/*

ENTRYPOINT ["dotnet", "RaspberryServer.dll"]
