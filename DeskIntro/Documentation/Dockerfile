FROM debian:bookworm-slim
RUN apt-get update && apt-get install -y --no-install-recommends doxygen && rm -rf /var/lib/apt/lists/*
WORKDIR /project
ENTRYPOINT ["doxygen", "Documentation/Doxyfile"]
